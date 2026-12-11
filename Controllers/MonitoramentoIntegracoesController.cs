using ImobAPI.Context;
using ImobAPI.Integrations.Asaas;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ImobAPI.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class MonitoramentoIntegracoesController : ControllerBase
    {
        private readonly ImobContext _context;

        public MonitoramentoIntegracoesController(ImobContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Obter(CancellationToken cancellationToken)
        {
            if (!RepasseConfiguracao.Administrador(_context, User)) return Forbid();

            var agora = DateTime.UtcNow;
            var pendentes = _context.EventosWebhookAsaas.AsNoTracking().Where(e => e.ProcessadoEmUtc == null);
            var totalPendentes = await pendentes.CountAsync(cancellationToken);
            var maisAntigo = await pendentes.MinAsync(e => (DateTime?)e.RecebidoEmUtc, cancellationToken);
            var repassesPorStatus = await _context.Repasses.AsNoTracking()
                .Where(r => r.Status == "NA_FILA" || r.Status == "ENVIANDO" || r.Status == "INCERTO" || r.Status == "BLOQUEADO" || r.Status == "REJEITADO" || r.Status == "FAILED" || r.Status == "CANCELLED")
                .GroupBy(r => r.Status)
                .Select(g => new { status = g.Key, quantidade = g.Count() })
                .ToListAsync(cancellationToken);
            var emailsPorSituacao = await _context.EnviosCobrancaEmail.AsNoTracking()
                .Where(e => e.Situacao == "EmEnvio" || e.Situacao == "FalhaOuIncerto")
                .GroupBy(e => e.Situacao)
                .Select(g => new { situacao = g.Key, quantidade = g.Count() })
                .ToListAsync(cancellationToken);
            var progressoEmails = await _context.ProgressosEmailCobranca.AsNoTracking()
                .Select(p => new { tipo = p.Tipo, ultimaReferencia = p.UltimaReferencia })
                .ToListAsync(cancellationToken);

            Response.Headers.CacheControl = "no-store";
            return Ok(new
            {
                consultadoEmUtc = agora,
                webhookAsaas = new { pendentes = totalPendentes, recebidoMaisAntigoEmUtc = maisAntigo },
                repasses = repassesPorStatus,
                emails = emailsPorSituacao,
                progressoEmails
            });
        }
    }
}
