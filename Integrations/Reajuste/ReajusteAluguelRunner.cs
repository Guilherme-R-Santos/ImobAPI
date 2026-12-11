using ImobAPI.Context;
using ImobAPI.Entities;
using ImobAPI.Integrations.Asaas;
using ImobAPI.Integrations.Asaas.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ImobAPI.Integrations.Reajuste
{
    public class ReajusteAluguelRunner
    {
        private static readonly string[] StatusEncerrados = { "RECEIVED", "CONFIRMED", "RECEIVED_IN_CASH", "REFUNDED", "CHARGEBACK_REQUESTED", "CHARGEBACK_DISPUTE", "DUNNING_REQUESTED", "DUNNING_RECEIVED" };

        private readonly ImobContext _context;
        private readonly IAsaasService _asaas;
        private readonly BancoCentralIndicesService _indices;
        private readonly ReajusteOptions _options;
        private readonly ILogger<ReajusteAluguelRunner> _logger;

        public ReajusteAluguelRunner(ImobContext context, IAsaasService asaas, BancoCentralIndicesService indices,
            IOptions<ReajusteOptions> options, ILogger<ReajusteAluguelRunner> logger)
        {
            _context = context;
            _asaas = asaas;
            _indices = indices;
            _options = options.Value;
            _logger = logger;
        }

        public async Task ExecutarAsync(DateTime hoje, CancellationToken ct)
        {
            var contratos = await _context.Contratos
                .Where(c => c.Ativo && c.DataInicioVigencia != null)
                .Select(c => c.Id).ToListAsync(ct);

            foreach (var id in contratos)
            {
                try { await ReajustarContratoAsync(id, hoje, ct); }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception ex) { _logger.LogError(ex, "Falha ao reajustar o contrato {ContratoId}; nova tentativa na próxima execução.", id); }
                _context.ChangeTracker.Clear();
            }
        }

        private async Task ReajustarContratoAsync(int contratoId, DateTime hoje, CancellationToken ct)
        {
            var contrato = await _context.Contratos.FirstAsync(c => c.Id == contratoId, ct);
            var inicio = contrato.DataInicioVigencia!.Value.Date;

            var dataBase = new[] { hoje.Year, hoje.Year + 1 }
                .Select(ano => AniversarioEm(inicio, ano))
                .Where(a => a > inicio && hoje >= a.AddDays(-_options.DiasAntecedencia) && hoje <= a.AddDays(_options.DiasTolerancia))
                .Cast<DateTime?>().FirstOrDefault();
            if (dataBase == null) return;
            var aniversario = dataBase.Value;

            if (await _context.ReajustesAluguel.AnyAsync(r => r.ContratoId == contratoId && r.DataBase == aniversario, ct)) return;

            // Último mês fechado antes do aniversário.
            var mesFinal = new DateTime(aniversario.Year, aniversario.Month, 1).AddMonths(-1);
            var ipca = await _indices.AcumuladoIpcaAsync(mesFinal, ct);
            var igpm = await _indices.AcumuladoIgpmAsync(mesFinal, ct);
            if (ipca == null || igpm == null)
            {
                _logger.LogInformation("Contrato {ContratoId}: índices até {Mes:MM/yyyy} ainda indisponíveis; reajuste adiado.", contratoId, mesFinal);
                return;
            }

            var usaIgpm = igpm.Value >= ipca.Value;
            var percentual = usaIgpm ? igpm.Value : ipca.Value;
            var fator = 1m + percentual / 100m;

            await using var transacao = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Contratos WITH (UPDLOCK, HOLDLOCK) WHERE Id = {contratoId}", ct);
            await _context.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Cobrancas WITH (UPDLOCK, HOLDLOCK) WHERE ContratoId = {contratoId}", ct);
            if (await _context.ReajustesAluguel.AnyAsync(r => r.ContratoId == contratoId && r.DataBase == aniversario, ct)) return;
            await _context.Entry(contrato).ReloadAsync(ct);
            var limite = aniversario.AddYears(1);
            var cobrancas = await _context.Cobrancas
                .Include(c => c.TipoCobranca)
                .Include(c => c.Contrato).ThenInclude(c => c.Contratante1)
                .Where(c => c.Contrato.Id == contratoId && c.Ativo && !c.Pago
                    && c.Vencimento >= aniversario && c.Vencimento < limite
                    && !StatusEncerrados.Contains(c.Status))
                .ToListAsync(ct);

            if (cobrancas.Any(c => c.EstadoCriacaoAsaas != 0))
            {
                _logger.LogWarning("Contrato {ContratoId}: reajuste adiado por cobrança com criação Asaas incerta ou legada.", contratoId);
                return;
            }
            var erros = 0;
            foreach (var cobranca in cobrancas)
            {
                cobranca.Valor = (double)Math.Round((decimal)cobranca.Valor * fator, 2, MidpointRounding.AwayFromZero);
                cobranca.DataAtualizacao = DateTime.Now;
                if (!await SincronizarAsync(cobranca)) erros++;
            }

            var valorAnterior = contrato.ValorContrato;
            contrato.ValorContrato = Math.Round(valorAnterior * fator, 2, MidpointRounding.AwayFromZero);
            contrato.DataAtualizacao = DateTime.Now;

            _context.ReajustesAluguel.Add(new ReajusteAluguel
            {
                ContratoId = contratoId,
                DataBase = aniversario,
                PercentualIpca = ipca.Value,
                PercentualIgpm = igpm.Value,
                IndiceAplicado = usaIgpm ? "IGPM" : "IPCA",
                PercentualAplicado = percentual,
                ValorContratoAnterior = valorAnterior,
                ValorContratoNovo = contrato.ValorContrato,
                CobrancasReajustadas = cobrancas.Count,
                CobrancasComErroAsaas = erros,
                DataExecucao = DateTime.Now
            });
            await _context.SaveChangesAsync(ct);
            await transacao.CommitAsync(ct);
            _logger.LogInformation("Contrato {ContratoId} reajustado em {Percentual}% ({Indice}); {Qtd} cobranças, {Erros} com erro no Asaas.",
                contratoId, percentual, usaIgpm ? "IGPM" : "IPCA", cobrancas.Count, erros);
        }

        private static DateTime AniversarioEm(DateTime inicio, int ano) =>
            new(ano, inicio.Month, Math.Min(inicio.Day, DateTime.DaysInMonth(ano, inicio.Month)));

        private async Task<bool> SincronizarAsync(Cobranca cobranca)
        {
            if (string.IsNullOrWhiteSpace(cobranca.IdCobrancaAsaas)) return true;
            try
            {
                var resposta = await _asaas.AtualizarCobrancaAsync(cobranca.IdCobrancaAsaas, new AsaasPaymentRequest
                {
                    Customer = cobranca.Contrato.Contratante1.IdClienteAsaas,
                    BillingType = MapBillingType(cobranca.TipoCobranca?.Nome),
                    Value = cobranca.Valor,
                    DueDate = cobranca.Vencimento?.ToString("yyyy-MM-dd"),
                    Description = cobranca.Nome,
                    ExternalReference = cobranca.ReferenciaCobrancaAsaas
                });
                cobranca.Status = resposta.Status;
                cobranca.LinkBoleto = resposta.BankSlipUrl ?? resposta.InvoiceUrl;
                cobranca.NossoNumero = resposta.NossoNumero;
                cobranca.valorLiquido = resposta.NetValue;
                cobranca.SincronizadoAsaas = true;
                cobranca.ErroSincronizacaoAsaas = null;
                return true;
            }
            catch (AsaasIntegrationException ex)
            {
                cobranca.SincronizadoAsaas = false;
                cobranca.ErroSincronizacaoAsaas = ex.Message;
                return false;
            }
        }

        private static string MapBillingType(string nome) => nome?.Trim().ToLowerInvariant() switch
        {
            "boleto" => "BOLETO",
            "pix" => "PIX",
            "cartão" or "cartao" => "CREDIT_CARD",
            _ => "UNDEFINED"
        };
    }
}
