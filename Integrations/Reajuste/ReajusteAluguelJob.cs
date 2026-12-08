using Microsoft.Extensions.Options;

namespace ImobAPI.Integrations.Reajuste
{
    public class ReajusteAluguelJob : BackgroundService
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly ReajusteOptions _options;
        private readonly ILogger<ReajusteAluguelJob> _logger;

        public ReajusteAluguelJob(IServiceScopeFactory scopes, IOptions<ReajusteOptions> options, ILogger<ReajusteAluguelJob> logger)
        {
            _scopes = scopes;
            _options = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_options.Habilitado)
            {
                _logger.LogInformation("Job de reajuste de aluguel desabilitado.");
                return;
            }
            if (_options.HoraExecucao < 0 || _options.HoraExecucao > 23)
            {
                _logger.LogError("Job de reajuste não iniciado: HoraExecucao inválida.");
                return;
            }

            TimeZoneInfo fuso;
            try { fuso = TimeZoneInfo.FindSystemTimeZoneById(_options.FusoHorario); }
            catch (Exception ex) when (ex is TimeZoneNotFoundException || ex is InvalidTimeZoneException || ex is ArgumentException)
            {
                _logger.LogError(ex, "Job de reajuste não iniciado: fuso horário inválido.");
                return;
            }

            DateTime? ultimaExecucao = null;
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var agora = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, fuso);
                    if (agora.Hour >= _options.HoraExecucao && ultimaExecucao != agora.Date)
                    {
                        using var scope = _scopes.CreateScope();
                        await scope.ServiceProvider.GetRequiredService<ReajusteAluguelRunner>().ExecutarAsync(agora.Date, stoppingToken);
                        ultimaExecucao = agora.Date;
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex) { _logger.LogError(ex, "Erro no job de reajuste; nova verificação em uma hora."); }

                try { await Task.Delay(TimeSpan.FromMinutes(ultimaExecucao == null ? 60 : 1), stoppingToken); }
                catch (OperationCanceledException) { break; }
            }
        }
    }
}
