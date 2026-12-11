using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ImobAPI.Integrations.Asaas;
using ImobAPI.Integrations.Asaas.Models;

namespace ImobAPI.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class CobrancaController : ControllerBase
    {
        public sealed class GeracaoBloqueadaException : InvalidOperationException
        {
            public GeracaoBloqueadaException(string mensagem) : base(mensagem) { }
        }

        public sealed class SincronizacaoConcorrenteException : Exception { }

        private readonly Context.ImobContext _context;
        private readonly IAsaasService _asaasService;
        public CobrancaController(Context.ImobContext context, IAsaasService asaasService)
        {
            _context = context;
            _asaasService = asaasService;
        }
        [HttpPost("Criar")]
        public async Task<IActionResult> Create(Entities.Cobranca cobranca)
        {
            if (!Guid.TryParse(Request.Headers["Idempotency-Key"].ToString(), out var chave))
                return BadRequest("Informe Idempotency-Key com um UUID exclusivo para esta cobrança.");
            var referencia = $"cob-{chave:N}";
            var existente = await _context.Cobrancas.AsNoTracking().FirstOrDefaultAsync(c => c.ReferenciaCobrancaAsaas == referencia);
            if (existente != null)
                return Conflict(new { mensagem = "Chave já utilizada; consulte a cobrança existente e use a retentativa se necessário.", cobrancaId = existente.Id });
            if ((cobranca.RepasseAutomatico || cobranca.ContaRepasse1 != null || cobranca.ContaRepasse2 != null) && !RepasseConfiguracao.Administrador(_context, User)) return Forbid();
            if (cobranca.RepasseAutomatico && cobranca.ContaRepasse1 == null && cobranca.ContaRepasse2 == null) return BadRequest("Informe ao menos um destinatário para o repasse automático.");
            var erroRepasse = RepasseConfiguracao.ValidarContas(cobranca.ContaRepasse1, cobranca.ContaRepasse2);
            if (erroRepasse != null) return BadRequest(erroRepasse);
            cobranca.Cadastrador = _context.Usuarios.Find(cobranca.Cadastrador.Id) ?? throw new Exception("Usuário cadastrador não encontrado");
            cobranca.Contrato = _context.Contratos.Include(c => c.Contratante1).FirstOrDefault(c => c.Id == cobranca.Contrato.Id) ?? throw new Exception("Contrato não encontrado");
            cobranca.TipoCobranca = _context.TiposCobranca.Find(cobranca.TipoCobranca.Id) ?? throw new Exception("Tipo de cobrança não encontrado");

            var contratante = cobranca.Contrato.Contratante1 ?? throw new Exception("Contrato não possui Contratante1 definido");
            if (string.IsNullOrWhiteSpace(contratante.IdClienteAsaas))
            {
                return BadRequest("O Contratante1 deste contrato ainda não possui cadastro no Asaas (IdClienteAsaas vazio). Cadastre/atualize o cliente antes de criar a cobrança.");
            }

            cobranca.Id = 0;
            cobranca.IdCobrancaAsaas = null;
            cobranca.ReferenciaCobrancaAsaas = referencia;
            cobranca.EstadoCriacaoAsaas = 0;
            cobranca.SincronizadoAsaas = false;
            cobranca.ErroSincronizacaoAsaas = null;
            cobranca.DataCadastro = DateTime.Now;
            cobranca.Ativo = true;
            _context.Cobrancas.Add(cobranca);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                _context.Entry(cobranca).State = EntityState.Detached;
                existente = await _context.Cobrancas.AsNoTracking().FirstOrDefaultAsync(c => c.ReferenciaCobrancaAsaas == referencia);
                if (existente == null) throw;
                return Conflict(new { mensagem = "Chave já utilizada; consulte a cobrança existente e use a retentativa se necessário.", cobrancaId = existente.Id });
            }
            try { await SincronizarComAsaasAsync(cobranca); }
            catch (SincronizacaoConcorrenteException) { return Conflict(new { mensagem = "Estado alterado durante a sincronização; consulte a cobrança antes de retentar.", cobrancaId = cobranca.Id }); }

            if (!cobranca.SincronizadoAsaas)
            {
                return StatusCode(201, new { mensagem = "Cobrança criada localmente, mas houve falha ao sincronizar com o Asaas. Use o endpoint de retentativa quando possível.", detalhes = cobranca.ErroSincronizacaoAsaas, cobranca });
            }

            return Ok(cobranca);
        }

        [NonAction]
        public async Task<List<Entities.Cobranca>> GerarCobrancasDoContratoAsync(int contratoId)
        {
            await using var transacao = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            await BloquearContratoAsync(contratoId);
            var cobrancas = await PersistirParcelasAsync(contratoId);
            await transacao.CommitAsync();
            await transacao.DisposeAsync();
            await SincronizarParcelasAsync(cobrancas);
            return cobrancas;
        }

        internal Task BloquearContratoAsync(int contratoId) =>
            _context.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Contratos WITH (UPDLOCK, HOLDLOCK) WHERE Id = {contratoId}");

        internal async Task<List<Entities.Cobranca>> PersistirParcelasAsync(int contratoId)
        {
            if (await _context.Cobrancas.AnyAsync(c => c.Contrato.Id == contratoId))
                throw new GeracaoBloqueadaException("Contrato possui histórico de cobranças; geração automática bloqueada.");
            var contrato = await _context.Contratos
                .Include(c => c.Cadastrador)
                .Include(c => c.Contratante1)
                .FirstOrDefaultAsync(c => c.Id == contratoId) ?? throw new Exception("Contrato não encontrado");
            await _context.Entry(contrato).ReloadAsync();
            await _context.Entry(contrato).Reference(c => c.Cadastrador).LoadAsync();
            await _context.Entry(contrato).Reference(c => c.Contratante1).LoadAsync();
            var tipoCobranca = _context.TiposCobranca.AsEnumerable()
                .FirstOrDefault(t => string.Equals(t.Nome?.Trim(), "boleto", StringComparison.OrdinalIgnoreCase))
                ?? _context.TiposCobranca.FirstOrDefault()
                ?? throw new Exception("Nenhum tipo de cobrança cadastrado");
            var inicio = contrato.DataInicioVigencia ?? DateTime.Today;
            var cobrancas = new List<Entities.Cobranca>();
            for (int i = 0; i < contrato.PrazoMeses; i++)
            {
                var mes = new DateTime(inicio.Year, inicio.Month, 1).AddMonths(i);
                var dia = Math.Clamp(contrato.Vencimento, 1, DateTime.DaysInMonth(mes.Year, mes.Month));
                var vencimento = new DateTime(mes.Year, mes.Month, dia);
                while (vencimento.DayOfWeek == DayOfWeek.Saturday || vencimento.DayOfWeek == DayOfWeek.Sunday)
                    vencimento = vencimento.AddDays(1);

                var cobranca = new Entities.Cobranca
                {
                    Cadastrador = contrato.Cadastrador,
                    Contrato = contrato,
                    TipoCobranca = tipoCobranca,
                    Nome = $"{contrato.Nome} - Parcela {i + 1}/{contrato.PrazoMeses}",
                    Valor = (double)contrato.ValorContrato,
                    Vencimento = vencimento,
                    RepasseAutomatico = contrato.RepasseAutomatico,
                    ContaRepasse1 = CopiarContaRepasse(contrato.ContaRepasse1),
                    ContaRepasse2 = CopiarContaRepasse(contrato.ContaRepasse2),
                    DataCadastro = DateTime.Now,
                    Ativo = true,
                    ReferenciaCobrancaAsaas = $"cob-{Guid.NewGuid():N}",
                    EstadoCriacaoAsaas = 0,
                    SincronizadoAsaas = false
                };

                if (string.IsNullOrWhiteSpace(contrato.Contratante1?.IdClienteAsaas))
                    cobranca.ErroSincronizacaoAsaas = "Contratante1 sem cadastro no Asaas (IdClienteAsaas vazio).";
                _context.Cobrancas.Add(cobranca);
                cobrancas.Add(cobranca);
            }
            await _context.SaveChangesAsync();
            return cobrancas;
        }

        internal async Task SincronizarParcelasAsync(List<Entities.Cobranca> cobrancas)
        {
            foreach (var cobranca in cobrancas)
                if (!string.IsNullOrWhiteSpace(cobranca.Contrato.Contratante1?.IdClienteAsaas))
                    await SincronizarComAsaasAsync(cobranca);
        }

        private static Entities.ContaRepasse CopiarContaRepasse(Entities.ContaRepasse conta)
        {
            if (conta == null) return null;
            return new Entities.ContaRepasse
            {
                Modalidade = conta.Modalidade,
                TipoValor = conta.TipoValor,
                Valor = conta.Valor,
                ChavePix = conta.ChavePix,
                TipoChavePix = conta.TipoChavePix,
                CodigoBanco = conta.CodigoBanco,
                NomeTitular = conta.NomeTitular,
                CpfCnpjTitular = conta.CpfCnpjTitular,
                DataNascimentoTitular = conta.DataNascimentoTitular,
                Agencia = conta.Agencia,
                Conta = conta.Conta,
                DigitoConta = conta.DigitoConta,
                TipoConta = conta.TipoConta
            };
        }

        private static AsaasPaymentRequest MontarAsaasRequest(Entities.Cobranca cobranca)
        {
            return new AsaasPaymentRequest
            {
                Customer = cobranca.Contrato.Contratante1.IdClienteAsaas,
                BillingType = MapBillingType(cobranca.TipoCobranca.Nome),
                Value = cobranca.Valor,
                DueDate = cobranca.Vencimento?.ToString("yyyy-MM-dd"),
                Description = cobranca.Nome,
                ExternalReference = cobranca.ReferenciaCobrancaAsaas
            };
        }

        private async Task SincronizarComAsaasAsync(Entities.Cobranca cobranca)
        {
            var request = MontarAsaasRequest(cobranca);
            try
            {
                if (!string.IsNullOrWhiteSpace(cobranca.IdCobrancaAsaas))
                {
                    var atualizada = await _asaasService.AtualizarCobrancaAsync(cobranca.IdCobrancaAsaas, request);
                    if (atualizada == null || atualizada.Id != cobranca.IdCobrancaAsaas)
                        throw new AsaasIntegrationException("Resposta de atualização sem o identificador esperado; preservado o vínculo existente.");
                    AplicarResposta(cobranca, atualizada);
                }
                else
                {
                    if (cobranca.EstadoCriacaoAsaas == 2 || string.IsNullOrWhiteSpace(cobranca.ReferenciaCobrancaAsaas))
                        throw new AsaasIntegrationException("Cobrança legada sem identificador Asaas: conciliação manual obrigatória antes de qualquer novo envio.");

                    if (request.Value <= 0 || !double.IsFinite(request.Value) || request.Value != Math.Round(request.Value, 2) ||
                        !DateTime.TryParseExact(request.DueDate, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _))
                        throw new AsaasIntegrationException("Valor ou vencimento inválido para criação segura.");
                    var dadosCriacao = System.Text.Json.JsonSerializer.Serialize(request);
                    var claimed = await _context.Cobrancas
                        .Where(c => c.Id == cobranca.Id && c.EstadoCriacaoAsaas == 0 && c.IdCobrancaAsaas == null && c.Ativo
                            && c.Nome == cobranca.Nome && c.Valor == cobranca.Valor && c.Vencimento == cobranca.Vencimento
                            && c.Contrato.Id == cobranca.Contrato.Id && c.TipoCobranca.Id == cobranca.TipoCobranca.Id
                            && c.Contrato.Contratante1.IdClienteAsaas == request.Customer && c.TipoCobranca.Nome == cobranca.TipoCobranca.Nome)
                        .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.EstadoCriacaoAsaas, 1)
                            .SetProperty(c => c.DadosCriacaoAsaas, dadosCriacao));
                    if (claimed == 1)
                    {
                        _context.Entry(cobranca).Property(c => c.DadosCriacaoAsaas).CurrentValue = dadosCriacao;
                        _context.Entry(cobranca).Property(c => c.DadosCriacaoAsaas).OriginalValue = dadosCriacao;
                        _context.Entry(cobranca).Property(c => c.EstadoCriacaoAsaas).CurrentValue = 1;
                        _context.Entry(cobranca).Property(c => c.EstadoCriacaoAsaas).OriginalValue = 1;
                        var criada = await _asaasService.CriarCobrancaAsync(request);
                        if (string.IsNullOrWhiteSpace(criada?.Id))
                            throw new AsaasIntegrationException("Asaas não retornou o identificador da cobrança; resultado incerto.");
                        AplicarResposta(cobranca, criada);
                        cobranca.EstadoCriacaoAsaas = 0;
                    }
                    else
                    {
                        await _context.Entry(cobranca).ReloadAsync();
                        if (!string.IsNullOrWhiteSpace(cobranca.IdCobrancaAsaas)) return;
                        if (cobranca.EstadoCriacaoAsaas != 1)
                            throw new AsaasIntegrationException("Estado de criação mudou; tente novamente.");
                        AsaasPaymentRequest original;
                        try { original = System.Text.Json.JsonSerializer.Deserialize<AsaasPaymentRequest>(cobranca.DadosCriacaoAsaas ?? ""); }
                        catch (System.Text.Json.JsonException) { throw new AsaasIntegrationException("Dados originais indisponíveis; conciliação manual obrigatória."); }
                        if (original == null || original.ExternalReference != cobranca.ReferenciaCobrancaAsaas)
                            throw new AsaasIntegrationException("Dados originais indisponíveis ou divergentes; conciliação manual obrigatória.");
                        var encontradas = await _asaasService.BuscarCobrancasPorReferenciaAsync(cobranca.ReferenciaCobrancaAsaas);
                        if (encontradas.Count != 1 || !PagamentoCorresponde(encontradas[0], original))
                            throw new AsaasIntegrationException("Resultado incerto ou divergente na consulta ao Asaas; não foi feito novo envio.");
                        request = original;
                        AplicarResposta(cobranca, encontradas[0]);
                        cobranca.EstadoCriacaoAsaas = 0;
                    }
                }
                await using var transacao = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                var atual = await _context.Cobrancas.AsNoTracking().Where(c => c.Id == cobranca.Id)
                    .Select(c => new { c.Nome, c.Valor, c.Vencimento, Cliente = c.Contrato.Contratante1.IdClienteAsaas, Tipo = c.TipoCobranca.Nome }).SingleAsync();
                var divergente = atual.Nome != request.Description || atual.Valor != request.Value ||
                    atual.Vencimento?.ToString("yyyy-MM-dd") != request.DueDate || atual.Cliente != request.Customer || MapBillingType(atual.Tipo) != request.BillingType;
                cobranca.SincronizadoAsaas = !divergente;
                cobranca.ErroSincronizacaoAsaas = divergente ? "Dados locais divergiram do envio; atualize a cobrança vinculada antes de considerá-la sincronizada." : null;
                try { await _context.SaveChangesAsync(); }
                catch (DbUpdateConcurrencyException) { throw new SincronizacaoConcorrenteException(); }
                await transacao.CommitAsync();
                return;
            }
            catch (Exception ex) when (ex is AsaasIntegrationException || ex is HttpRequestException || ex is TaskCanceledException || ex is System.Text.Json.JsonException || ex is System.IO.IOException)
            {
                if (ex is AsaasIntegrationException erro && erro.EnvioComprovadamenteNaoRealizado && cobranca.EstadoCriacaoAsaas == 1)
                    cobranca.EstadoCriacaoAsaas = 0;
                cobranca.SincronizadoAsaas = false;
                cobranca.ErroSincronizacaoAsaas = ex.Message;
            }
            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateConcurrencyException) { throw new SincronizacaoConcorrenteException(); }
        }

        private static bool PagamentoCorresponde(AsaasPaymentResponse pagamento, AsaasPaymentRequest original)
        {
            return pagamento != null && !string.IsNullOrWhiteSpace(pagamento.Id) &&
                pagamento.ExternalReference == original.ExternalReference && pagamento.Customer == original.Customer &&
                pagamento.BillingType == original.BillingType && double.IsFinite(pagamento.Value) &&
                pagamento.Value == original.Value && pagamento.DueDate == original.DueDate &&
                original.Value > 0 && original.Value == Math.Round(original.Value, 2) &&
                DateTime.TryParseExact(original.DueDate, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _);
        }

        private static void AplicarResposta(Entities.Cobranca cobranca, AsaasPaymentResponse pagamento)
        {
            cobranca.IdCobrancaAsaas = pagamento.Id;
            cobranca.Status = pagamento.Status;
            cobranca.LinkBoleto = pagamento.BankSlipUrl ?? pagamento.InvoiceUrl;
            cobranca.NossoNumero = pagamento.NossoNumero;
            cobranca.valorLiquido = pagamento.NetValue;
        }

        private static string MapBillingType(string tipoCobrancaNome)
        {
            return tipoCobrancaNome?.Trim().ToLowerInvariant() switch
            {
                "boleto" => "BOLETO",
                "pix" => "PIX",
                "cartão" or "cartao" => "CREDIT_CARD",
                "ted" => "UNDEFINED",
                _ => "UNDEFINED"
            };
        }
        [HttpGet("ObterTodos")]
        public IActionResult GetAll()
        {
            var cobrancas = _context.Cobrancas.Where(c => c.Ativo)
                .Include(i => i.Contrato)
                .Include(i => i.TipoCobranca)
                .ToList();
            return Ok(cobrancas);
        }
        [HttpGet("ObterPorId/{id}")]
        public IActionResult GetById(int id)
        {
            var existingCobranca = _context.Cobrancas.Find(id);
            if (existingCobranca == null || existingCobranca.Ativo == false)
            {
                return NotFound("Cobrança não encontrada.");
            }
            return Ok(existingCobranca);
        }
        [HttpGet("ObterPorContrato/{contratoId}")]
        public IActionResult GetByContrato(int contratoId)
        {
            var cobrancas = _context.Cobrancas.Where(c => c.Contrato.Id == contratoId && c.Ativo).ToList();
            return Ok(cobrancas);
        }
        [HttpGet("ObterPorTipo/{tipoId}")]
        public IActionResult GetByTipo(int tipoId)
        {
            var cobrancas = _context.Cobrancas.Where(c => c.TipoCobranca.Id == tipoId && c.Ativo).ToList();
            return Ok(cobrancas);
        }
        [HttpGet("ObterPorStatus/{status}")]
        public IActionResult GetByStatus(string status)
        {
            var cobrancas = _context.Cobrancas.Where(c => c.Status == status && c.Ativo).ToList();
            return Ok(cobrancas);
        }
        [HttpPut("Inativar/{id}")]
        public async Task<IActionResult> Inactivate(int id)
        {
            var existingCobranca = _context.Cobrancas.Find(id);
            if (existingCobranca == null)
            {
                return NotFound("Cobrança não encontrada.");
            }

            if (string.IsNullOrWhiteSpace(existingCobranca.IdCobrancaAsaas) && existingCobranca.EstadoCriacaoAsaas != 0)
                return Conflict("Criação incerta: concilie antes de inativar a cobrança.");
            var erroCancelamentoAsaas = await InativarCobrancaAsync(existingCobranca);
            _context.SaveChanges();

            if (erroCancelamentoAsaas != null)
            {
                return StatusCode(502, new { mensagem = "Cobrança inativada localmente, mas houve falha ao cancelar no Asaas.", detalhes = erroCancelamentoAsaas.Message, cobranca = existingCobranca });
            }

            return Ok(existingCobranca);
        }

        [HttpPut("InativarLista")]
        public async Task<IActionResult> InactivateList([FromBody] List<int> cobrancaIds)
        {
            if (cobrancaIds == null || cobrancaIds.Count == 0)
            {
                return BadRequest("Informe ao menos um ID de cobrança.");
            }

            var resultados = new List<object>();
            var houveFalha = false;
            foreach (var id in cobrancaIds.Distinct())
            {
                var cobranca = _context.Cobrancas.Find(id);
                if (cobranca == null)
                {
                    houveFalha = true;
                    resultados.Add(new { id, inativada = false, mensagem = "Cobrança não encontrada." });
                    continue;
                }

                if (string.IsNullOrWhiteSpace(cobranca.IdCobrancaAsaas) && cobranca.EstadoCriacaoAsaas != 0)
                {
                    houveFalha = true;
                    resultados.Add(new { id, inativada = false, mensagem = "Criação incerta: concilie antes de inativar a cobrança." });
                    continue;
                }
                var erroCancelamentoAsaas = await InativarCobrancaAsync(cobranca);
                if (erroCancelamentoAsaas != null)
                {
                    houveFalha = true;
                    resultados.Add(new { id, inativada = true, sincronizadoAsaas = false, detalhes = erroCancelamentoAsaas.Message, cobranca });
                }
                else
                {
                    resultados.Add(new { id, inativada = true, sincronizadoAsaas = true, cobranca });
                }
            }

            _context.SaveChanges();
            return houveFalha ? StatusCode(207, resultados) : Ok(resultados);
        }

        private async Task<AsaasIntegrationException?> InativarCobrancaAsync(Entities.Cobranca cobranca)
        {
            if (string.IsNullOrWhiteSpace(cobranca.IdCobrancaAsaas) && cobranca.EstadoCriacaoAsaas != 0)
                return new AsaasIntegrationException("Criação incerta: concilie antes de inativar a cobrança.");
            AsaasIntegrationException? erroCancelamentoAsaas = null;
            if (!string.IsNullOrWhiteSpace(cobranca.IdCobrancaAsaas))
            {
                try
                {
                    var respostaAsaas = await _asaasService.CancelarCobrancaAsync(cobranca.IdCobrancaAsaas);
                    if (!respostaAsaas.Deleted)
                    {
                        throw new AsaasIntegrationException("O Asaas não confirmou o cancelamento da cobrança.", 502);
                    }

                    cobranca.Status = "DELETED";
                    cobranca.SincronizadoAsaas = true;
                    cobranca.ErroSincronizacaoAsaas = null;
                }
                catch (AsaasIntegrationException ex)
                {
                    erroCancelamentoAsaas = ex;
                    cobranca.SincronizadoAsaas = false;
                    cobranca.ErroSincronizacaoAsaas = ex.Message;
                }
            }

            cobranca.Ativo = false;
            cobranca.DataInativacao = DateTime.Now;
            cobranca.DataAtualizacao = DateTime.Now;
            return erroCancelamentoAsaas;
        }

        [HttpPut("Atualizar/{id}")]
        public async Task<IActionResult> Update(int id, Entities.Cobranca updatedCobranca)
        {
            var existingCobranca = _context.Cobrancas
                .Include(c => c.Contrato).ThenInclude(ct => ct.Contratante1)
                .Include(c => c.TipoCobranca)
                .FirstOrDefault(c => c.Id == id);
            if (existingCobranca == null)
            {
                return NotFound("Cobrança não encontrada.");
            }
            if ((updatedCobranca.RepasseAutomatico || updatedCobranca.ContaRepasse1 != null || updatedCobranca.ContaRepasse2 != null || existingCobranca.ContaRepasse1 != null || existingCobranca.ContaRepasse2 != null) && !RepasseConfiguracao.Administrador(_context, User)) return Forbid();
            if (updatedCobranca.RepasseAutomatico && updatedCobranca.ContaRepasse1 == null && updatedCobranca.ContaRepasse2 == null) return BadRequest("Informe ao menos um destinatário para o repasse automático.");
            var erroRepasse = RepasseConfiguracao.ValidarContas(updatedCobranca.ContaRepasse1, updatedCobranca.ContaRepasse2);
            if (erroRepasse != null) return BadRequest(erroRepasse);
            if (string.IsNullOrWhiteSpace(existingCobranca.IdCobrancaAsaas) && existingCobranca.EstadoCriacaoAsaas != 0)
                return Conflict("Criação incerta: concilie antes de alterar a cobrança.");
            existingCobranca.TipoCobranca = _context.TiposCobranca.Find(updatedCobranca.TipoCobranca.Id) ?? throw new Exception("Tipo de cobrança não encontrado");
            existingCobranca.Contrato = _context.Contratos.Include(c => c.Contratante1).FirstOrDefault(c => c.Id == updatedCobranca.Contrato.Id) ?? throw new Exception("Contrato não encontrado");
            existingCobranca.Nome = updatedCobranca.Nome;
            existingCobranca.Valor = updatedCobranca.Valor;
            existingCobranca.Vencimento = updatedCobranca.Vencimento;
            existingCobranca.RepasseAutomatico = updatedCobranca.RepasseAutomatico;
            existingCobranca.ContaRepasse1 = updatedCobranca.ContaRepasse1;
            existingCobranca.ContaRepasse2 = updatedCobranca.ContaRepasse2;
            existingCobranca.ComprovanteEnviado = updatedCobranca.ComprovanteEnviado;

            var contratante = existingCobranca.Contrato.Contratante1 ?? throw new Exception("Contrato não possui Contratante1 definido");
            if (string.IsNullOrWhiteSpace(contratante.IdClienteAsaas))
            {
                return BadRequest("O Contratante1 deste contrato ainda não possui cadastro no Asaas (IdClienteAsaas vazio). Cadastre/atualize o cliente antes de atualizar a cobrança.");
            }

            existingCobranca.DataAtualizacao = DateTime.Now;
            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateConcurrencyException) { return Conflict("A cobrança está sendo sincronizada; tente novamente."); }
            try { await SincronizarComAsaasAsync(existingCobranca); }
            catch (SincronizacaoConcorrenteException) { return Conflict(new { mensagem = "Estado alterado durante a sincronização; consulte a cobrança antes de retentar.", cobrancaId = id }); }

            if (!existingCobranca.SincronizadoAsaas)
            {
                return Ok(new { mensagem = "Cobrança atualizada localmente, mas houve falha ao sincronizar com o Asaas. Use o endpoint de retentativa quando possível.", detalhes = existingCobranca.ErroSincronizacaoAsaas, cobranca = existingCobranca });
            }

            return Ok(existingCobranca);
        }
        [HttpPost("RetentarSincronizacaoAsaas/{id}")]
        public async Task<IActionResult> RetentarSincronizacaoAsaas(int id)
        {
            var cobranca = _context.Cobrancas
                .Include(c => c.Contrato).ThenInclude(ct => ct.Contratante1)
                .Include(c => c.TipoCobranca)
                .FirstOrDefault(c => c.Id == id);
            if (cobranca == null)
            {
                return NotFound("Cobrança não encontrada.");
            }

            var contratante = cobranca.Contrato.Contratante1 ?? throw new Exception("Contrato não possui Contratante1 definido");
            if (string.IsNullOrWhiteSpace(contratante.IdClienteAsaas))
            {
                return BadRequest("O Contratante1 deste contrato ainda não possui cadastro no Asaas (IdClienteAsaas vazio). Cadastre/atualize o cliente antes de retentar a sincronização.");
            }

            try { await SincronizarComAsaasAsync(cobranca); }
            catch (SincronizacaoConcorrenteException) { return Conflict(new { mensagem = "Estado alterado durante a sincronização; consulte a cobrança antes de retentar.", cobrancaId = id }); }
            cobranca.DataAtualizacao = DateTime.Now;
            _context.SaveChanges();

            if (!cobranca.SincronizadoAsaas)
            {
                return StatusCode(502, new { mensagem = "Falha ao sincronizar cobrança com o Asaas.", detalhes = cobranca.ErroSincronizacaoAsaas, cobranca });
            }

            return Ok(cobranca);
        }
        [HttpPut("Ativar/{id}")]
        public IActionResult Activate(int id)
        {
            var existingCobranca = _context.Cobrancas.Find(id);
            if (existingCobranca == null)
            {
                return NotFound("Cobrança não encontrada.");
            }
            existingCobranca.Ativo = true;
            existingCobranca.DataAtualizacao = DateTime.Now;
            existingCobranca.DataInativacao = null;
            _context.SaveChanges();
            return Ok(existingCobranca);
        }
    }
}
