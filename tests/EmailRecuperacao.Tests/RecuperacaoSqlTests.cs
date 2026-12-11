using System.Collections.Concurrent;
using ImobAPI.Context;
using ImobAPI.Entities;
using ImobAPI.Integrations.Email;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

public sealed class SqlFactAttribute : FactAttribute
{
    public SqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("EMAIL_TEST_SQL")))
            Skip = "Defina EMAIL_TEST_SQL com conexão a SQL Server de teste capaz de criar bancos exclusivos.";
    }
}

public class RecuperacaoSqlTests
{
    private sealed class Sender : IEmailCobrancaSender
    {
        public ConcurrentBag<string> Textos { get; } = new();
        public ConcurrentBag<string> Tentativas { get; } = new();
        public async Task EnviarAsync(string destinatario, string assunto, string texto, CancellationToken cancellationToken)
        {
            Tentativas.Add(texto);
            await Task.Delay(50, cancellationToken);
            if (texto == "falha") throw new InvalidOperationException("resultado incerto simulado");
            Textos.Add(texto);
        }
    }

    [SqlFact]
    public async Task MigraERecuperaComConcorrenciaEPoliticaConservadora()
    {
        var builder = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("EMAIL_TEST_SQL"))
        {
            InitialCatalog = "ImobEmailTest_" + Guid.NewGuid().ToString("N"),
            TrustServerCertificate = true
        };
        var dbOptions = new DbContextOptionsBuilder<ImobContext>().UseSqlServer(builder.ConnectionString).Options;
        var options = new EmailCobrancaOptions { FusoHorario = "UTC", HoraEnvio = 8, TextoMensal = "{Cobranca}", TextoVencimento = "{Cobranca}", AssuntoMensal = "a", AssuntoVencimento = "a" };
        var sender = new Sender();
        var today = DateTime.UtcNow.Date;
        var now = today.AddHours(10);
        using var db = new ImobContext(dbOptions);
        try
        {
            await db.Database.MigrateAsync();
            var contrato = new Contrato { Contratante1 = new Cliente { Nome = "Teste", Email = "teste@example.org" } };
            Cobranca Charge(string nome, DateTime due) => new() { Nome = nome, Contrato = contrato, Ativo = true, Status = "PENDING", Vencimento = due, LinkBoleto = "https://example.org/boleto" };
            var normal = Charge("normal", today);
            var overdue = Charge("vencida", today.AddDays(-1));
            var paid = Charge("paga", today); paid.Pago = true;
            var inactive = Charge("inativa", today); inactive.Ativo = false;
            var uncertain = Charge("incerta", today);
            var failure = Charge("falha", today);
            db.AddRange(normal, overdue, paid, inactive, uncertain, failure);
            await db.SaveChangesAsync();
            db.EnviosCobrancaEmail.Add(new EnvioCobrancaEmail { CobrancaId = uncertain.Id, Tipo = CobrancaEmailJobRunner.Vencimento, Referencia = today, Situacao = "EmEnvio", IniciadoEmUtc = DateTime.UtcNow });
            await db.SaveChangesAsync();

            async Task Run(string tipo, DateTime time)
            {
                using var context = new ImobContext(dbOptions);
                var runner = new CobrancaEmailJobRunner(context, sender, Options.Create(options), NullLogger<CobrancaEmailJobRunner>.Instance);
                var recovery = new CobrancaEmailRecuperacao(context, runner, Options.Create(options), NullLogger<CobrancaEmailRecuperacao>.Instance);
                await recovery.ExecutarAsync(tipo, time, CancellationToken.None);
            }

            await Run(CobrancaEmailJobRunner.Vencimento, today.AddHours(7));
            Assert.Empty(sender.Tentativas);
            Assert.Equal(today.AddDays(-1), (await db.ProgressosEmailCobranca.AsNoTracking().SingleAsync(p => p.Tipo == CobrancaEmailJobRunner.Vencimento)).UltimaReferencia);
            await db.ProgressosEmailCobranca.Where(p => p.Tipo == CobrancaEmailJobRunner.Vencimento).ExecuteUpdateAsync(s => s.SetProperty(p => p.UltimaReferencia, today.AddDays(-2)));
            await Task.WhenAll(Run(CobrancaEmailJobRunner.Vencimento, now), Run(CobrancaEmailJobRunner.Vencimento, now));
            Assert.Equal(new[] { "normal" }, sender.Textos.ToArray());
            Assert.Equal(today, (await db.ProgressosEmailCobranca.AsNoTracking().SingleAsync(p => p.Tipo == CobrancaEmailJobRunner.Vencimento)).UltimaReferencia);
            Assert.Equal(3, await db.EnviosCobrancaEmail.CountAsync());
            Assert.Equal("FalhaOuIncerto", (await db.EnviosCobrancaEmail.AsNoTracking().SingleAsync(e => e.CobrancaId == failure.Id)).Situacao);
            Assert.Equal(1, sender.Tentativas.Count(t => t == "falha"));

            options.DiasAposVencimento = 5;
            await db.ProgressosEmailCobranca.Where(p => p.Tipo == CobrancaEmailJobRunner.Vencimento).ExecuteUpdateAsync(s => s.SetProperty(p => p.UltimaReferencia, today.AddDays(-2)));
            await Run(CobrancaEmailJobRunner.Vencimento, now);
            Assert.Equal(1, sender.Textos.Count(t => t == "vencida"));
            Assert.Equal(1, sender.Textos.Count(t => t == "normal"));

            options.DiasAposVencimento = 0;
            options.DiasMaximosRecuperacao = 3;
            options.MaxPeriodosPorVerificacao = 2;
            await db.ProgressosEmailCobranca.Where(p => p.Tipo == CobrancaEmailJobRunner.Vencimento).ExecuteUpdateAsync(s => s.SetProperty(p => p.UltimaReferencia, today.AddDays(-6)));
            await Run(CobrancaEmailJobRunner.Vencimento, now);
            Assert.Equal(today.AddDays(-2), (await db.ProgressosEmailCobranca.AsNoTracking().SingleAsync(p => p.Tipo == CobrancaEmailJobRunner.Vencimento)).UltimaReferencia);

            var month = new DateTime(today.Year, today.Month, 1);
            await Run(CobrancaEmailJobRunner.Mensal, month.AddDays(1).AddHours(7));
            Assert.Equal(month, (await db.ProgressosEmailCobranca.AsNoTracking().SingleAsync(p => p.Tipo == CobrancaEmailJobRunner.Mensal)).UltimaReferencia);
            Assert.DoesNotContain("normal", sender.Textos.Skip(2));
            await db.ProgressosEmailCobranca.Where(p => p.Tipo == CobrancaEmailJobRunner.Mensal).ExecuteUpdateAsync(s => s.SetProperty(p => p.UltimaReferencia, month.AddMonths(-1)));
            options.DiasMaximosRecuperacao = 31;
            await Run(CobrancaEmailJobRunner.Mensal, month.AddDays(1).AddHours(7));
            Assert.Equal(2, sender.Textos.Count(t => t == "normal"));
            Assert.Equal(1, sender.Textos.Count(t => t == "vencida"));
            Assert.DoesNotContain("paga", sender.Textos);
            Assert.DoesNotContain("inativa", sender.Textos);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
