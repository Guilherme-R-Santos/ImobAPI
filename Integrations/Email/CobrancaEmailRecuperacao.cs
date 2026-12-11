using ImobAPI.Context;
using ImobAPI.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ImobAPI.Integrations.Email
{
    public class CobrancaEmailRecuperacao
    {
        private readonly ImobContext _context;
        private readonly CobrancaEmailJobRunner _runner;
        private readonly EmailCobrancaOptions _options;
        private readonly ILogger<CobrancaEmailRecuperacao> _logger;

        public CobrancaEmailRecuperacao(ImobContext context, CobrancaEmailJobRunner runner, IOptions<EmailCobrancaOptions> options, ILogger<CobrancaEmailRecuperacao> logger)
        {
            _context = context;
            _runner = runner;
            _options = options.Value;
            _logger = logger;
        }

        public async Task ExecutarAsync(string tipo, DateTime agora, CancellationToken cancellationToken)
        {
            var mensal = tipo == CobrancaEmailJobRunner.Mensal;
            if (!mensal && tipo != CobrancaEmailJobRunner.Vencimento) throw new ArgumentOutOfRangeException(nameof(tipo));
            var atual = mensal ? new DateTime(agora.Year, agora.Month, 1) : agora.Date;
            var ultimoAgendado = (mensal && agora.Day > 1) || agora.Hour >= _options.HoraEnvio ? atual : Anterior(tipo, atual);
            var inicial = mensal && agora.Day != 1 ? atual : Anterior(tipo, atual);
            var progresso = await _context.ProgressosEmailCobranca.AsNoTracking().SingleOrDefaultAsync(p => p.Tipo == tipo, cancellationToken);
            if (progresso == null)
            {
                _context.ProgressosEmailCobranca.Add(new ProgressoEmailCobranca { Tipo = tipo, UltimaReferencia = inicial });
                try { await _context.SaveChangesAsync(cancellationToken); }
                catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && (sql.Number == 2601 || sql.Number == 2627))
                {
                    _context.ChangeTracker.Clear();
                    if (!await _context.ProgressosEmailCobranca.AnyAsync(p => p.Tipo == tipo, cancellationToken)) throw;
                }
            }

            var processados = 0;
            while (processados < _options.MaxPeriodosPorVerificacao)
            {
                var cursor = await _context.ProgressosEmailCobranca.AsNoTracking().Where(p => p.Tipo == tipo)
                    .Select(p => p.UltimaReferencia).SingleAsync(cancellationToken);
                var proximo = Proximo(tipo, cursor);
                if (proximo > ultimoAgendado) break;

                var limite = agora.Date.AddDays(-_options.DiasMaximosRecuperacao);
                if (proximo < limite)
                {
                    var primeiroPermitido = mensal ? new DateTime(limite.Year, limite.Month, 1) : limite;
                    if (primeiroPermitido < limite) primeiroPermitido = Proximo(tipo, primeiroPermitido);
                    var destino = Anterior(tipo, primeiroPermitido);
                    if (destino > ultimoAgendado) destino = ultimoAgendado;
                    if (await AvancarAsync(tipo, cursor, destino, cancellationToken))
                        _logger.LogWarning("Job {Tipo}: períodos de {Inicio:yyyy-MM-dd} até {Fim:yyyy-MM-dd} descartados por excederem a janela de recuperação.", tipo, proximo, destino);
                    continue;
                }

                await _runner.ExecutarAsync(tipo, proximo, cancellationToken);
                await AvancarAsync(tipo, cursor, proximo, cancellationToken);
                processados++;
            }

            // Preserve a verificação frequente do período corrente para cobranças criadas após a primeira execução.
            if (CobrancaEmailJob.DeveExecutar(tipo, agora, _options.HoraEnvio))
                await _runner.ExecutarAsync(tipo, atual, cancellationToken);
        }

        private async Task<bool> AvancarAsync(string tipo, DateTime anterior, DateTime proximo, CancellationToken cancellationToken)
        {
            return await _context.ProgressosEmailCobranca.Where(p => p.Tipo == tipo && p.UltimaReferencia == anterior)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.UltimaReferencia, proximo), cancellationToken) == 1;
        }

        public static DateTime Proximo(string tipo, DateTime referencia) => tipo == CobrancaEmailJobRunner.Mensal ? referencia.AddMonths(1) : referencia.AddDays(1);
        public static DateTime Anterior(string tipo, DateTime referencia) => tipo == CobrancaEmailJobRunner.Mensal ? referencia.AddMonths(-1) : referencia.AddDays(-1);
    }
}
