using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ImobAPI.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class ContratoController : ControllerBase
    {
        private readonly Context.ImobContext _context;
        private readonly ImobAPI.Integrations.Asaas.IAsaasService _asaasService;
        public ContratoController(Context.ImobContext context, ImobAPI.Integrations.Asaas.IAsaasService asaasService)
        {
            _context = context;
            _asaasService = asaasService;
        }

        private IQueryable<Entities.Contrato> ContratosComIncludes()
        {
            return _context.Contratos
                .Include(c => c.Cadastrador)
                .Include(c => c.TipoContrato)
                .Include(c => c.Proprietario)
                .Include(c => c.Proprietario)
                    .ThenInclude(p => p.TipoCliente)
                .Include(c => c.Contratante1)
                .Include(c => c.Contratante1)
                    .ThenInclude(c1 => c1.TipoCliente)
                .Include(c => c.Contratante2)
                .Include(c => c.Contratante2)
                    .ThenInclude(c2 => c2.TipoCliente)
                .Include(c => c.Contratante3)
                .Include(c => c.Contratante3)
                    .ThenInclude(c3 => c3.TipoCliente)
                .Include(c => c.Contratante4)
                .Include(c => c.Contratante4)
                    .ThenInclude(c4 => c4.TipoCliente)
                .Include(c => c.Fiador)
                .Include(c => c.Fiador)
                .Include(c => c.Fiador2)
                    .ThenInclude(f => f.TipoCliente)
                .Include(c => c.Imovel)
                .Include(c => c.Imovel)
                    .ThenInclude(i => i.TipoImovel)
                .Include(c => c.Imovel)
                    .ThenInclude(i => i.Intencao)
                .Include(c => c.Imovel)
                    .ThenInclude(i => i.Proprietario)
                .Include(c => c.Imovel)
                    .ThenInclude(i => i.Proprietario)
                        .ThenInclude(p => p.TipoCliente)
                .Include(c => c.ObjetoContrato)
                .Include(c => c.ModalidadeContrato);
        }

        [HttpPost("Criar")]
        public async Task<IActionResult> Create(Entities.Contrato contrato)
        {
            if (!Guid.TryParse(Request.Headers["Idempotency-Key"].ToString(), out var chave))
                return BadRequest("Informe Idempotency-Key com um UUID exclusivo para este contrato.");
            var chaveCriacao = chave.ToString("N");
            var anterior = await _context.Contratos.AsNoTracking().FirstOrDefaultAsync(c => c.ChaveCriacao == chaveCriacao);
            if (anterior != null)
                return Conflict(new { mensagem = "Chave já utilizada; consulte o contrato existente.", contratoId = anterior.Id });
            if ((contrato.RepasseAutomatico || contrato.ContaRepasse1 != null || contrato.ContaRepasse2 != null) && !ImobAPI.Integrations.Asaas.RepasseConfiguracao.Administrador(_context, User)) return Forbid();
            if (contrato.RepasseAutomatico && contrato.ContaRepasse1 == null && contrato.ContaRepasse2 == null) return BadRequest("Informe ao menos um destinatário para o repasse automático.");
            var erroRepasse = ImobAPI.Integrations.Asaas.RepasseConfiguracao.ValidarContas(contrato.ContaRepasse1, contrato.ContaRepasse2);
            if (erroRepasse != null) return BadRequest(erroRepasse);
            if (!TestemunhasValidas(contrato)) return BadRequest("Informe e-mails válidos e distintos para as testemunhas.");
            contrato.Id = 0;
            contrato.ChaveCriacao = chaveCriacao;
            contrato.IdDocumentoAutentique = null;
            contrato.EnvioAutentiqueEmAndamento = false;
            contrato.Cadastrador = _context.Usuarios.Find(contrato.Cadastrador.Id) ?? throw new Exception("Usuário cadastrador não encontrado");
            contrato.TipoContrato = _context.TiposContrato.Find(contrato.TipoContrato.Id) ?? throw new Exception("Tipo de contrato não encontrado");
            contrato.Proprietario = _context.Clientes.Find(contrato.Proprietario.Id) ?? throw new Exception("Proprietário não encontrado");
            contrato.Contratante1 = _context.Clientes.Find(contrato.Contratante1.Id) ?? throw new Exception("Contratante 1 não encontrado");
            if (contrato.Contratante2 != null)
                contrato.Contratante2 = _context.Clientes.Find(contrato.Contratante2.Id) ?? throw new Exception("Contratante 2 não encontrado");
            if (contrato.Contratante3 != null)
                contrato.Contratante3 = _context.Clientes.Find(contrato.Contratante3.Id) ?? throw new Exception("Contratante 3 não encontrado");
            if (contrato.Contratante4 != null)
                contrato.Contratante4 = _context.Clientes.Find(contrato.Contratante4.Id) ?? throw new Exception("Contratante 4 não encontrado");
            if (contrato.Fiador != null)
                contrato.Fiador = _context.Clientes.Find(contrato.Fiador.Id) ?? throw new Exception("Fiador não encontrado");
            if (contrato.Fiador2 != null)
                contrato.Fiador2 = _context.Clientes.Find(contrato.Fiador2.Id) ?? throw new Exception("Fiador 2 não encontrado");
            contrato.Imovel = _context.Imoveis.Find(contrato.Imovel.Id) ?? throw new Exception("Imóvel não encontrado");
            contrato.ObjetoContrato = _context.ObjetosContrato.Find(contrato.ObjetoContrato.Id) ?? throw new Exception("Objeto do contrato não encontrado");
            contrato.ModalidadeContrato = _context.ModalidadesContrato.Find(contrato.ModalidadeContrato.Id) ?? throw new Exception("Modalidade do contrato não encontrada");
            contrato.DataCadastro = DateTime.Now;
            contrato.Ativo = true;
            _context.Contratos.Add(contrato);
            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                _context.Entry(contrato).State = EntityState.Detached;
                anterior = await _context.Contratos.AsNoTracking().FirstOrDefaultAsync(c => c.ChaveCriacao == chaveCriacao);
                if (anterior == null) throw;
                return Conflict(new { mensagem = "Chave já utilizada; consulte o contrato existente.", contratoId = anterior.Id });
            }
            var cobrancaController = new CobrancaController(_context, _asaasService);
            try { await cobrancaController.GerarCobrancasDoContratoAsync(contrato.Id); }
            catch (CobrancaController.SincronizacaoConcorrenteException)
            {
                return Conflict(new { mensagem = "Estado de cobrança alterado durante a sincronização; consulte o contrato e suas cobranças.", contratoId = contrato.Id });
            }
            return Ok(contrato);
        }
        [HttpGet("ObterTodos")]
        public IActionResult GetAll()
        {
            var contratos = ContratosComIncludes()
                .Where(c => c.Ativo).ToList();
            return Ok(contratos);
        }
        [HttpGet("ObterPorId/{id}")]
        public IActionResult GetById(int id)
        {
            var existingContrato = ContratosComIncludes()
                .FirstOrDefault(c => c.Id == id && c.Ativo);

            if (existingContrato == null)
            {
                return NotFound("Contrato não encontrado.");
            }
            return Ok(existingContrato);
        }

        [HttpGet("DadosProprietarioParaRepasse/{id}")]
        public IActionResult DadosProprietarioParaRepasse(int id)
        {
            if (!ImobAPI.Integrations.Asaas.RepasseConfiguracao.Administrador(_context, User)) return Forbid();
            var contrato = _context.Contratos.Include(c => c.Proprietario).FirstOrDefault(c => c.Id == id && c.Ativo);
            if (contrato == null) return NotFound("Contrato não encontrado.");
            if (contrato.Proprietario == null) return BadRequest("Contrato sem proprietário cadastrado.");
            return Ok(DadosParaRepasse(contrato.Proprietario));
        }

        [HttpGet("DadosClienteParaRepasse/{id}")]
        public IActionResult DadosClienteParaRepasse(int id)
        {
            if (!ImobAPI.Integrations.Asaas.RepasseConfiguracao.Administrador(_context, User)) return Forbid();
            var cliente = _context.Clientes.AsNoTracking().FirstOrDefault(c => c.Id == id && c.Ativo);
            if (cliente == null) return NotFound("Cliente não encontrado.");
            return Ok(DadosParaRepasse(cliente));
        }

        private static Entities.ContaRepasse DadosParaRepasse(Entities.Cliente cliente)
        {
            return new Entities.ContaRepasse
            {
                NomeTitular = cliente.Nome,
                CpfCnpjTitular = cliente.CpfCnpj,
                DataNascimentoTitular = cliente.DataNascimento,
                ChavePix = cliente.ChavePix,
                CodigoBanco = cliente.CodBanco,
                Agencia = cliente.Agencia,
                Conta = cliente.Conta
            };
        }

        [HttpGet("ObterPorProprietario/{proprietarioId}")]
        public IActionResult GetByProprietario(int proprietarioId)
        {
            var contratos = ContratosComIncludes()
                .Where(c => c.Proprietario.Id == proprietarioId && c.Ativo)
                .ToList();
            return Ok(contratos);
        }
        [HttpGet("ObterPorContratante/{contratanteId}")]
        public IActionResult GetByContratante(int contratanteId)
        {
            var contratos = ContratosComIncludes()
                .Where(c => (c.Contratante1.Id == contratanteId ||
                             (c.Contratante2 != null && c.Contratante2.Id == contratanteId) ||
                             (c.Contratante3 != null && c.Contratante3.Id == contratanteId) ||
                             (c.Contratante4 != null && c.Contratante4.Id == contratanteId)) && c.Ativo)
                .ToList();
            return Ok(contratos);
        }
        [HttpPut("Inativar/{id}")]
        public IActionResult Inactivate(int id)
        {
            var existingContrato = _context.Contratos.Find(id);
            if (existingContrato == null || existingContrato.Ativo == false)
            {
                return NotFound("Contrato não encontrado.");
            }
            existingContrato.Ativo = false;
            existingContrato.DataInativacao = DateTime.Now;
            existingContrato.DataAtualizacao = DateTime.Now;
            _context.SaveChanges();
            return Ok(existingContrato);
        }
        [HttpPut("Atualizar/{id}")]
        public async Task<IActionResult> Update(int id, Entities.Contrato contrato)
        {
            var cobrancaController = new CobrancaController(_context, _asaasService);
            await using var transacao = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            await cobrancaController.BloquearContratoAsync(id);
            var existingContrato = _context.Contratos.Find(id);
            if (existingContrato == null || existingContrato.Ativo == false)
            {
                return NotFound("Contrato não encontrado.");
            }
            if ((contrato.RepasseAutomatico || contrato.ContaRepasse1 != null || contrato.ContaRepasse2 != null || existingContrato.ContaRepasse1 != null || existingContrato.ContaRepasse2 != null) && !ImobAPI.Integrations.Asaas.RepasseConfiguracao.Administrador(_context, User)) return Forbid();
            if (contrato.RepasseAutomatico && contrato.ContaRepasse1 == null && contrato.ContaRepasse2 == null) return BadRequest("Informe ao menos um destinatário para o repasse automático.");
            var erroRepasse = ImobAPI.Integrations.Asaas.RepasseConfiguracao.ValidarContas(contrato.ContaRepasse1, contrato.ContaRepasse2);
            if (erroRepasse != null) return BadRequest(erroRepasse);
            if (!TestemunhasValidas(contrato)) return BadRequest("Informe e-mails válidos e distintos para as testemunhas.");
            if (existingContrato.EnvioAutentiqueEmAndamento) return Conflict("Há um envio à Autentique em andamento ou pendente de conciliação.");
            if (await _context.Cobrancas.AnyAsync(c => c.Contrato.Id == id))
                return Conflict(new { mensagem = "Contrato possui histórico de cobranças; atualização bloqueada.", contratoAtualizado = false });
            existingContrato.Testemunha1 = contrato.Testemunha1;
            existingContrato.Testemunha2 = contrato.Testemunha2;
            existingContrato.Testemunha3 = contrato.Testemunha3;
            existingContrato.TipoContrato = _context.TiposContrato.Find(contrato.TipoContrato.Id) ?? throw new Exception("Tipo de contrato não encontrado");
            existingContrato.Proprietario = _context.Clientes.Find(contrato.Proprietario.Id) ?? throw new Exception("Proprietário não encontrado");
            existingContrato.Contratante1 = _context.Clientes.Find(contrato.Contratante1.Id) ?? throw new Exception("Contratante 1 não encontrado");
            if (contrato.Contratante2 != null)
                existingContrato.Contratante2 = _context.Clientes.Find(contrato.Contratante2.Id) ?? throw new Exception("Contratante 2 não encontrado");
            else
                existingContrato.Contratante2 = null;
            if (contrato.Contratante3 != null)
                existingContrato.Contratante3 = _context.Clientes.Find(contrato.Contratante3.Id) ?? throw new Exception("Contratante 3 não encontrado");
            else
                existingContrato.Contratante3 = null;
            if (contrato.Contratante4 != null)
                existingContrato.Contratante4 = _context.Clientes.Find(contrato.Contratante4.Id) ?? throw new Exception("Contratante 4 não encontrado");
            else
                existingContrato.Contratante4 = null;
            if (contrato.Fiador != null)
                existingContrato.Fiador = _context.Clientes.Find(contrato.Fiador.Id) ?? throw new Exception("Fiador não encontrado");
            else
                existingContrato.Fiador = null;
            if (contrato.Fiador2 != null)
                existingContrato.Fiador2 = _context.Clientes.Find(contrato.Fiador2.Id) ?? throw new Exception("Fiador 2 não encontrado");
            else
                existingContrato.Fiador2 = null;
            existingContrato.Imovel = _context.Imoveis.Find(contrato.Imovel.Id) ?? throw new Exception("Imóvel não encontrado");
            existingContrato.ObjetoContrato = _context.ObjetosContrato.Find(contrato.ObjetoContrato.Id) ?? throw new Exception("Objeto do contrato não encontrado");
            existingContrato.ModalidadeContrato = _context.ModalidadesContrato.Find(contrato.ModalidadeContrato.Id) ?? throw new Exception("Modalidade do contrato não encontrada");
            existingContrato.PrazoMeses = contrato.PrazoMeses;
            existingContrato.Vencimento = contrato.Vencimento;
            existingContrato.DataFimVigencia = contrato.DataFimVigencia;
            existingContrato.PropostaSegFianca = contrato.PropostaSegFianca;
            existingContrato.ApoliceSegFianca = contrato.ApoliceSegFianca;
            existingContrato.DataInicioVigencia = contrato.DataInicioVigencia;
            existingContrato.Nome = contrato.Nome;
            existingContrato.ValorContrato = contrato.ValorContrato;
            existingContrato.RepasseAutomatico = contrato.RepasseAutomatico;
            existingContrato.ContaRepasse1 = contrato.ContaRepasse1;
            existingContrato.ContaRepasse2 = contrato.ContaRepasse2;
            existingContrato.DataAtualizacao = DateTime.Now;
            await _context.SaveChangesAsync();
            var parcelas = await cobrancaController.PersistirParcelasAsync(id);
            await transacao.CommitAsync();
            await transacao.DisposeAsync();
            try { await cobrancaController.SincronizarParcelasAsync(parcelas); }
            catch (CobrancaController.SincronizacaoConcorrenteException)
            {
                return Conflict(new { mensagem = "Estado de cobrança alterado durante a sincronização; consulte as cobranças.", contratoAtualizado = true });
            }
            return Ok(existingContrato);
        }

        private static bool TestemunhasValidas(Entities.Contrato contrato)
        {
            var emails = new[] { contrato.Testemunha1, contrato.Testemunha2, contrato.Testemunha3 }
                .Where(e => !string.IsNullOrWhiteSpace(e)).Select(e => e.Trim()).ToArray();
            if (emails.Any(e => e.Length > 255 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(e)) ||
                emails.Distinct(StringComparer.OrdinalIgnoreCase).Count() != emails.Length) return false;
            contrato.Testemunha1 = string.IsNullOrWhiteSpace(contrato.Testemunha1) ? null : contrato.Testemunha1.Trim();
            contrato.Testemunha2 = string.IsNullOrWhiteSpace(contrato.Testemunha2) ? null : contrato.Testemunha2.Trim();
            contrato.Testemunha3 = string.IsNullOrWhiteSpace(contrato.Testemunha3) ? null : contrato.Testemunha3.Trim();
            return true;
        }
    }
}
