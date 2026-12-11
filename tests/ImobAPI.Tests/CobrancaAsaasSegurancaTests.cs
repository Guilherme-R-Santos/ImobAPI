using System.Net.Http.Json;
using System.Net;
using ImobAPI.Context;
using ImobAPI.Controllers;
using ImobAPI.Entities;
using ImobAPI.Integrations.Asaas;
using ImobAPI.Integrations.Asaas.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Data.Common;
using Xunit;
using ImobAPI.Integrations.Reajuste;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImobAPI.Tests;

public class CobrancaAsaasSegurancaTests
{
    [SqlServerFact]
    public async Task ResultadoIncertoNuncaReenviaEConciliacaoAdotaPagamento()
    {
        var server = Environment.GetEnvironmentVariable("IMOB_TEST_SQL_SERVER");
        if (string.IsNullOrEmpty(server)) return;
        var cs = new SqlConnectionStringBuilder { DataSource = server, InitialCatalog = "ImobTesteCobranca_" + Guid.NewGuid().ToString("N"), IntegratedSecurity = true, TrustServerCertificate = true }.ConnectionString;
        var options = new DbContextOptionsBuilder<ImobContext>().UseSqlServer(cs).Options;
        await using var db = new ImobContext(options);
        try
        {
            await db.Database.MigrateAsync();
            var cliente = new Cliente { IdClienteAsaas = "cus_1" };
            var contrato = new Contrato { Contratante1 = cliente };
            var tipo = new TipoCobranca { Nome = "boleto" };
            var cobranca = new Cobranca { Contrato = contrato, TipoCobranca = tipo, Ativo = true, Valor = 100, Vencimento = new DateTime(2026, 12, 15), ReferenciaCobrancaAsaas = "cob-" + Guid.NewGuid().ToString("N") };
            db.Cobrancas.Add(cobranca);
            await db.SaveChangesAsync();
            var fake = new FakeAsaas();
            await using var db1 = new ImobContext(options);
            await using var db2 = new ImobContext(options);
            var primeira = new CobrancaController(db1, fake).RetentarSincronizacaoAsaas(cobranca.Id);
            await fake.Iniciada.Task.WaitAsync(TimeSpan.FromSeconds(15));
            var segunda = await new CobrancaController(db2, fake).RetentarSincronizacaoAsaas(cobranca.Id);
            Assert.Equal(502, Assert.IsType<ObjectResult>(segunda).StatusCode);
            Assert.Equal(1, fake.Envios);
            fake.Liberar.SetResult();
            Assert.Equal(502, Assert.IsType<ObjectResult>(await primeira).StatusCode);
            await using var db3 = new ImobContext(options);
            var terceira = await new CobrancaController(db3, fake).RetentarSincronizacaoAsaas(cobranca.Id);
            Assert.Equal(502, Assert.IsType<ObjectResult>(terceira).StatusCode);
            Assert.Equal(1, fake.Envios);
            fake.Resultado = new AsaasPaymentResponse { Id = "pay_1", Customer = "cus_1", ExternalReference = cobranca.ReferenciaCobrancaAsaas, Value = 100, DueDate = "2026-12-15", BillingType = "BOLETO" };
            fake.Resultado.Value = 101;
            await using (var divergente = new ImobContext(options))
                Assert.Equal(502, Assert.IsType<ObjectResult>(await new CobrancaController(divergente, fake).RetentarSincronizacaoAsaas(cobranca.Id)).StatusCode);
            fake.Resultado.Value = 100;
            fake.Resultado.DueDate = "2026-12-16";
            await using (var divergente = new ImobContext(options))
                Assert.Equal(502, Assert.IsType<ObjectResult>(await new CobrancaController(divergente, fake).RetentarSincronizacaoAsaas(cobranca.Id)).StatusCode);
            fake.Resultado.DueDate = "2026-12-15";
            await using var db4 = new ImobContext(options);
            Assert.IsType<OkObjectResult>(await new CobrancaController(db4, fake).RetentarSincronizacaoAsaas(cobranca.Id));
            await using var verificacao = new ImobContext(options);
            var salvo = await verificacao.Cobrancas.SingleAsync();
            Assert.Equal("pay_1", salvo.IdCobrancaAsaas);
            Assert.Equal(0, salvo.EstadoCriacaoAsaas);
            Assert.Equal(1, fake.Envios);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    [SqlServerFact]
    public async Task CriacaoIndividualExigeChaveEDistingueFalhaAntesDoEnvio()
    {
        var server = Environment.GetEnvironmentVariable("IMOB_TEST_SQL_SERVER");
        if (string.IsNullOrEmpty(server)) return;
        var cs = new SqlConnectionStringBuilder { DataSource = server, InitialCatalog = "ImobTesteCobranca_" + Guid.NewGuid().ToString("N"), IntegratedSecurity = true, TrustServerCertificate = true }.ConnectionString;
        var options = new DbContextOptionsBuilder<ImobContext>().UseSqlServer(cs).Options;
        await using var db = new ImobContext(options);
        try
        {
            await db.Database.MigrateAsync();
            var usuario = new Usuario();
            var contrato = new Contrato { Contratante1 = new Cliente { IdClienteAsaas = "cus_1" } };
            var tipo = new TipoCobranca { Nome = "boleto" };
            db.AddRange(usuario, contrato, tipo);
            await db.SaveChangesAsync();
            var fake = new FakeAsaas { FalhaSegura = true };
            Cobranca Nova() => new() { Cadastrador = new Usuario { Id = usuario.Id }, Contrato = new Contrato { Id = contrato.Id }, TipoCobranca = new TipoCobranca { Id = tipo.Id }, Valor = 100, Vencimento = new DateTime(2026, 12, 15) };
            var chave = Guid.NewGuid().ToString();
            var controller = new CobrancaController(db, fake) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
            Assert.IsType<BadRequestObjectResult>(await controller.Create(Nova()));
            controller.Request.Headers["Idempotency-Key"] = chave;
            Assert.Equal(201, Assert.IsType<ObjectResult>(await controller.Create(Nova())).StatusCode);
            var salva = await db.Cobrancas.SingleAsync();
            Assert.Equal(0, salva.EstadoCriacaoAsaas);
            Assert.Null(salva.IdCobrancaAsaas);
            Assert.IsType<ConflictObjectResult>(await controller.Create(Nova()));
            Assert.Equal(1, fake.Envios);
            fake.FalhaSegura = false;
            fake.Liberar.SetResult();
            Assert.Equal(502, Assert.IsType<ObjectResult>(await controller.RetentarSincronizacaoAsaas(salva.Id)).StatusCode);
            Assert.Equal(1, salva.EstadoCriacaoAsaas);
            Assert.Equal(2, fake.Envios);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    [SqlServerFact]
    public async Task GeracaoPersisteTodasParcelasERecusaGeracaoConcorrente()
    {
        var cs = new SqlConnectionStringBuilder { DataSource = Environment.GetEnvironmentVariable("IMOB_TEST_SQL_SERVER"), InitialCatalog = "ImobTesteCobranca_" + Guid.NewGuid().ToString("N"), IntegratedSecurity = true, TrustServerCertificate = true }.ConnectionString;
        var options = new DbContextOptionsBuilder<ImobContext>().UseSqlServer(cs).Options;
        await using var db = new ImobContext(options);
        try
        {
            await db.Database.MigrateAsync();
            var contrato = new Contrato { Nome = "Teste", Contratante1 = new Cliente { IdClienteAsaas = "cus_1" }, PrazoMeses = 2, Vencimento = 5, ValorContrato = 100 };
            db.AddRange(contrato, new TipoCobranca { Nome = "boleto" });
            await db.SaveChangesAsync();
            var fake = new FakeAsaas();
            await using var db1 = new ImobContext(options);
            var primeira = new CobrancaController(db1, fake).GerarCobrancasDoContratoAsync(contrato.Id);
            await fake.Iniciada.Task.WaitAsync(TimeSpan.FromSeconds(15));
            await using var verificacao = new ImobContext(options);
            var parcelas = await verificacao.Cobrancas.AsNoTracking().ToListAsync();
            Assert.Equal(2, parcelas.Count);
            Assert.Equal(2, parcelas.Select(c => c.ReferenciaCobrancaAsaas).Distinct().Count());
            await using var db2 = new ImobContext(options);
            await Assert.ThrowsAsync<CobrancaController.GeracaoBloqueadaException>(() => new CobrancaController(db2, fake).GerarCobrancasDoContratoAsync(contrato.Id));
            fake.Liberar.SetResult();
            await primeira;
            Assert.Equal(2, fake.Envios);
            await using var db3 = new ImobContext(options);
            Assert.All(await db3.Cobrancas.ToListAsync(), c => Assert.Equal(1, c.EstadoCriacaoAsaas));
            foreach (var parcela in await db3.Cobrancas.ToListAsync()) { parcela.Pago = true; parcela.Ativo = false; }
            await db3.SaveChangesAsync();
            await using var db4 = new ImobContext(options);
            await Assert.ThrowsAsync<CobrancaController.GeracaoBloqueadaException>(() => new CobrancaController(db4, fake).GerarCobrancasDoContratoAsync(contrato.Id));
            Assert.Equal(2, await db4.Cobrancas.CountAsync());
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    [SqlServerFact]
    public async Task CriacaoContratoRepetidaOuConcorrenteNaoCriaOutroContrato()
    {
        var cs = new SqlConnectionStringBuilder { DataSource = Environment.GetEnvironmentVariable("IMOB_TEST_SQL_SERVER"), InitialCatalog = "ImobTesteCobranca_" + Guid.NewGuid().ToString("N"), IntegratedSecurity = true, TrustServerCertificate = true }.ConnectionString;
        var options = new DbContextOptionsBuilder<ImobContext>().UseSqlServer(cs).Options;
        await using var db = new ImobContext(options);
        try
        {
            await db.Database.MigrateAsync();
            var usuario = new Usuario(); var cliente = new Cliente { IdClienteAsaas = "cus_1" }; var tipo = new TipoContrato();
            var imovel = new Imovel(); var objeto = new ObjetoContrato(); var modalidade = new ModalidadeContrato();
            db.AddRange(usuario, cliente, tipo, imovel, objeto, modalidade, new TipoCobranca { Nome = "boleto" });
            await db.SaveChangesAsync();
            Contrato Novo() => new() { Nome = "Teste", Cadastrador = new Usuario { Id = usuario.Id }, Contratante1 = new Cliente { Id = cliente.Id }, Proprietario = new Cliente { Id = cliente.Id }, TipoContrato = new TipoContrato { Id = tipo.Id }, Imovel = new Imovel { Id = imovel.Id }, ObjetoContrato = new ObjetoContrato { Id = objeto.Id }, ModalidadeContrato = new ModalidadeContrato { Id = modalidade.Id }, PrazoMeses = 1, Vencimento = 5, ValorContrato = 100 };
            var chave = Guid.NewGuid().ToString(); var fake = new FakeAsaas();
            ContratoController Controller(ImobContext context) { var c = new ContratoController(context, fake) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } }; c.Request.Headers["Idempotency-Key"] = chave; return c; }
            await using var db1 = new ImobContext(options);
            await using var db2 = new ImobContext(options);
            var primeira = Controller(db1).Create(Novo());
            var segunda = Controller(db2).Create(Novo());
            await fake.Iniciada.Task.WaitAsync(TimeSpan.FromSeconds(15));
            fake.Liberar.SetResult();
            var resultados = await Task.WhenAll(primeira, segunda);
            Assert.Single(resultados.OfType<OkObjectResult>());
            Assert.Single(resultados.OfType<ConflictObjectResult>());
            await using var db3 = new ImobContext(options);
            Assert.IsType<ConflictObjectResult>(await Controller(db3).Create(Novo()));
            Assert.Equal(1, await db3.Contratos.CountAsync());
            Assert.Equal(1, await db3.Cobrancas.CountAsync());
            Assert.Equal(1, fake.Envios);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    [SqlServerFact]
    public async Task ConcorrenciaNaGravacaoNaoRetornaSucessoEnganoso()
    {
        var cs = new SqlConnectionStringBuilder { DataSource = Environment.GetEnvironmentVariable("IMOB_TEST_SQL_SERVER"), InitialCatalog = "ImobTesteCobranca_" + Guid.NewGuid().ToString("N"), IntegratedSecurity = true, TrustServerCertificate = true }.ConnectionString;
        var options = new DbContextOptionsBuilder<ImobContext>().UseSqlServer(cs).Options;
        await using var db = new ImobContext(options);
        try
        {
            await db.Database.MigrateAsync();
            var cobranca = new Cobranca { Ativo = true, Contrato = new Contrato { Contratante1 = new Cliente { IdClienteAsaas = "cus_1" } }, TipoCobranca = new TipoCobranca { Nome = "boleto" }, Valor = 100, Vencimento = new DateTime(2026, 12, 15), ReferenciaCobrancaAsaas = "cob-" + Guid.NewGuid().ToString("N") };
            db.Cobrancas.Add(cobranca); await db.SaveChangesAsync();
            var fake = new FakeAsaas(); await using var db1 = new ImobContext(options);
            var envio = new CobrancaController(db1, fake).RetentarSincronizacaoAsaas(cobranca.Id);
            await fake.Iniciada.Task.WaitAsync(TimeSpan.FromSeconds(15));
            fake.Resultado = new AsaasPaymentResponse { Id = "pay_1", Customer = "cus_1", ExternalReference = cobranca.ReferenciaCobrancaAsaas, Value = 100, DueDate = "2026-12-15", BillingType = "BOLETO" };
            await using var db2 = new ImobContext(options);
            Assert.IsType<OkObjectResult>(await new CobrancaController(db2, fake).RetentarSincronizacaoAsaas(cobranca.Id));
            fake.Liberar.SetResult();
            Assert.IsType<ConflictObjectResult>(await envio);
            await using var db3 = new ImobContext(options);
            Assert.Equal("pay_1", (await db3.Cobrancas.SingleAsync()).IdCobrancaAsaas);
            Assert.Equal(1, fake.Envios);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    [SqlServerFact]
    public async Task ConciliacaoUsaSnapshotMesmoSeClienteDoContratoMudar()
    {
        var cs = new SqlConnectionStringBuilder { DataSource = Environment.GetEnvironmentVariable("IMOB_TEST_SQL_SERVER"), InitialCatalog = "ImobTesteCobranca_" + Guid.NewGuid().ToString("N"), IntegratedSecurity = true, TrustServerCertificate = true }.ConnectionString;
        var options = new DbContextOptionsBuilder<ImobContext>().UseSqlServer(cs).Options;
        await using var db = new ImobContext(options);
        try
        {
            await db.Database.MigrateAsync();
            var cobranca = new Cobranca { Ativo = true, Contrato = new Contrato { Contratante1 = new Cliente { IdClienteAsaas = "cus_1" } }, TipoCobranca = new TipoCobranca { Nome = "boleto" }, Valor = 100, Vencimento = new DateTime(2026, 12, 15), ReferenciaCobrancaAsaas = "cob-" + Guid.NewGuid().ToString("N") };
            db.Cobrancas.Add(cobranca); await db.SaveChangesAsync();
            var fake = new FakeAsaas(); await using var db1 = new ImobContext(options);
            var envio = new CobrancaController(db1, fake).RetentarSincronizacaoAsaas(cobranca.Id);
            await fake.Iniciada.Task.WaitAsync(TimeSpan.FromSeconds(15));
            await using var db2 = new ImobContext(options);
            var cliente = await db2.Clientes.SingleAsync(); cliente.IdClienteAsaas = "cus_2"; await db2.SaveChangesAsync();
            fake.Resultado = new AsaasPaymentResponse { Id = "pay_1", Customer = "cus_1", ExternalReference = cobranca.ReferenciaCobrancaAsaas, Value = 100, DueDate = "2026-12-15", BillingType = "BOLETO" };
            await using var db3 = new ImobContext(options);
            Assert.Equal(502, Assert.IsType<ObjectResult>(await new CobrancaController(db3, fake).RetentarSincronizacaoAsaas(cobranca.Id)).StatusCode);
            await using var db4 = new ImobContext(options);
            var salva = await db4.Cobrancas.SingleAsync();
            Assert.Equal("pay_1", salva.IdCobrancaAsaas);
            Assert.False(salva.SincronizadoAsaas);
            fake.Liberar.SetResult();
            Assert.IsType<ConflictObjectResult>(await envio);
            Assert.Equal(1, fake.Envios);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    [SqlServerFact]
    public async Task ReajusteNaoMutaCobrancaComEnvioEmAndamento()
    {
        var cs = new SqlConnectionStringBuilder { DataSource = Environment.GetEnvironmentVariable("IMOB_TEST_SQL_SERVER"), InitialCatalog = "ImobTesteCobranca_" + Guid.NewGuid().ToString("N"), IntegratedSecurity = true, TrustServerCertificate = true }.ConnectionString;
        var options = new DbContextOptionsBuilder<ImobContext>().UseSqlServer(cs).Options;
        await using var db = new ImobContext(options);
        try
        {
            await db.Database.MigrateAsync();
            var contrato = new Contrato { Ativo = true, DataInicioVigencia = new DateTime(2025, 1, 1), ValorContrato = 100, Contratante1 = new Cliente { IdClienteAsaas = "cus_1" } };
            var cobranca = new Cobranca { Ativo = true, Contrato = contrato, TipoCobranca = new TipoCobranca { Nome = "boleto" }, Valor = 100, Vencimento = new DateTime(2026, 2, 1), ReferenciaCobrancaAsaas = "cob-" + Guid.NewGuid().ToString("N") };
            db.Cobrancas.Add(cobranca); await db.SaveChangesAsync();
            var fake = new FakeAsaas(); await using var db1 = new ImobContext(options);
            var envio = new CobrancaController(db1, fake).RetentarSincronizacaoAsaas(cobranca.Id);
            await fake.Iniciada.Task.WaitAsync(TimeSpan.FromSeconds(15));
            var op = Options.Create(new ReajusteOptions());
            var indices = new BancoCentralIndicesService(new HttpClient(new IndicesHandler()), op);
            await using var db2 = new ImobContext(options);
            await new ReajusteAluguelRunner(db2, fake, indices, op, NullLogger<ReajusteAluguelRunner>.Instance).ExecutarAsync(new DateTime(2026, 1, 1), CancellationToken.None);
            await using var db3 = new ImobContext(options);
            Assert.Equal(100, (await db3.Cobrancas.SingleAsync()).Valor);
            Assert.Equal(100, (await db3.Contratos.SingleAsync()).ValorContrato);
            Assert.Empty(await db3.ReajustesAluguel.ToListAsync());
            fake.Liberar.SetResult(); await envio;
            await db3.Cobrancas.Where(c => c.Id == cobranca.Id).ExecuteUpdateAsync(setters => setters.SetProperty(c => c.EstadoCriacaoAsaas, 0));
            await using var db4 = new ImobContext(options);
            await new ReajusteAluguelRunner(db4, fake, indices, op, NullLogger<ReajusteAluguelRunner>.Instance).ExecutarAsync(new DateTime(2026, 1, 1), CancellationToken.None);
            await using var db5 = new ImobContext(options);
            Assert.True((await db5.Cobrancas.SingleAsync()).Valor > 100);
            Assert.Single(await db5.ReajustesAluguel.ToListAsync());
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    private sealed class IndicesHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var dados = Enumerable.Range(1, 12).Select(m => new { data = $"01/{m:00}/2025", valor = "1" });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(dados) });
        }
    }

    [SqlServerFact]
    public async Task AtualizacaoComHistoricoNaoPersisteNenhumCampo()
    {
        var cs = new SqlConnectionStringBuilder { DataSource = Environment.GetEnvironmentVariable("IMOB_TEST_SQL_SERVER"), InitialCatalog = "ImobTesteCobranca_" + Guid.NewGuid().ToString("N"), IntegratedSecurity = true, TrustServerCertificate = true }.ConnectionString;
        var options = new DbContextOptionsBuilder<ImobContext>().UseSqlServer(cs).Options;
        await using var db = new ImobContext(options);
        try
        {
            await db.Database.MigrateAsync();
            var cliente = new Cliente();
            var contrato = new Contrato { Nome = "Original", ValorContrato = 100, Ativo = true, Contratante1 = cliente };
            db.Cobrancas.Add(new Cobranca { Contrato = contrato, Pago = true, Ativo = false, Valor = 100 });
            await db.SaveChangesAsync();
            await using var db1 = new ImobContext(options);
            var controller = new ContratoController(db1, new FakeAsaas());
            Assert.IsType<ConflictObjectResult>(await controller.Update(contrato.Id, new Contrato { Nome = "Alterado", ValorContrato = 200, Contratante1 = new Cliente() }));
            await using var verificacao = new ImobContext(options);
            var salvo = await verificacao.Contratos.Include(c => c.Contratante1).SingleAsync();
            Assert.Equal("Original", salvo.Nome);
            Assert.Equal(100, salvo.ValorContrato);
            Assert.Equal(cliente.Id, salvo.Contratante1.Id);
            Assert.Null(salvo.DataAtualizacao);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    [SqlServerFact]
    public async Task AtualizacaoEGeracaoConcorrentesNaoCriamParcelasComDadosInconsistentes()
    {
        var cs = new SqlConnectionStringBuilder { DataSource = Environment.GetEnvironmentVariable("IMOB_TEST_SQL_SERVER"), InitialCatalog = "ImobTesteCobranca_" + Guid.NewGuid().ToString("N"), IntegratedSecurity = true, TrustServerCertificate = true }.ConnectionString;
        var options = new DbContextOptionsBuilder<ImobContext>().UseSqlServer(cs).Options;
        await using var db = new ImobContext(options);
        try
        {
            await db.Database.MigrateAsync();
            var usuario = new Usuario(); var antigo = new Cliente(); var novo = new Cliente(); var tipo = new TipoContrato();
            var imovel = new Imovel(); var objeto = new ObjetoContrato(); var modalidade = new ModalidadeContrato();
            var contrato = new Contrato { Nome = "Original", ValorContrato = 100, Ativo = true, Contratante1 = antigo, Cadastrador = usuario, PrazoMeses = 1, Vencimento = 5 };
            db.AddRange(contrato, novo, tipo, imovel, objeto, modalidade, new TipoCobranca { Nome = "boleto" });
            await db.SaveChangesAsync();
            var atualizado = new Contrato { Nome = "Alterado", ValorContrato = 200, Contratante1 = new Cliente { Id = novo.Id }, Proprietario = new Cliente { Id = antigo.Id }, TipoContrato = new TipoContrato { Id = tipo.Id }, Imovel = new Imovel { Id = imovel.Id }, ObjetoContrato = new ObjetoContrato { Id = objeto.Id }, ModalidadeContrato = new ModalidadeContrato { Id = modalidade.Id }, PrazoMeses = 1, Vencimento = 5 };
            var inicio = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var update = Task.Run(async () => { await inicio.Task; await using var ctx = new ImobContext(options); return await new ContratoController(ctx, new FakeAsaas()).Update(contrato.Id, atualizado); });
            var gerar = Task.Run(async () => { await inicio.Task; await using var ctx = new ImobContext(options); try { await new CobrancaController(ctx, new FakeAsaas()).GerarCobrancasDoContratoAsync(contrato.Id); return true; } catch (CobrancaController.GeracaoBloqueadaException) { return false; } });
            inicio.SetResult();
            var resultado = await update.WaitAsync(TimeSpan.FromSeconds(30));
            var gerou = await gerar.WaitAsync(TimeSpan.FromSeconds(30));
            await using var verificacao = new ImobContext(options);
            var salvo = await verificacao.Contratos.Include(c => c.Contratante1).SingleAsync();
            var parcela = await verificacao.Cobrancas.SingleAsync();
            if (resultado is OkObjectResult)
            {
                Assert.False(gerou); Assert.Equal(200, salvo.ValorContrato); Assert.Equal(novo.Id, salvo.Contratante1.Id); Assert.Equal(200, parcela.Valor); Assert.StartsWith("Alterado", parcela.Nome);
            }
            else
            {
                Assert.IsType<ConflictObjectResult>(resultado); Assert.True(gerou); Assert.Equal(100, salvo.ValorContrato); Assert.Equal(antigo.Id, salvo.Contratante1.Id); Assert.Equal(100, parcela.Valor); Assert.StartsWith("Original", parcela.Nome);
            }
            Assert.Equal(1, await verificacao.Cobrancas.CountAsync());
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    [SqlServerFact]
    public async Task FalhaAoPrepararParcelasReverteAtualizacaoDoContrato()
    {
        var cs = new SqlConnectionStringBuilder { DataSource = Environment.GetEnvironmentVariable("IMOB_TEST_SQL_SERVER"), InitialCatalog = "ImobTesteCobranca_" + Guid.NewGuid().ToString("N"), IntegratedSecurity = true, TrustServerCertificate = true }.ConnectionString;
        var options = new DbContextOptionsBuilder<ImobContext>().UseSqlServer(cs).Options;
        await using var db = new ImobContext(options);
        try
        {
            await db.Database.MigrateAsync();
            var cliente = new Cliente(); var tipo = new TipoContrato(); var imovel = new Imovel(); var objeto = new ObjetoContrato(); var modalidade = new ModalidadeContrato();
            var contrato = new Contrato { Nome = "Original", ValorContrato = 100, Ativo = true, Contratante1 = cliente };
            db.AddRange(contrato, tipo, imovel, objeto, modalidade); await db.SaveChangesAsync();
            var alterado = new Contrato { Nome = "Alterado", ValorContrato = 200, Contratante1 = new Cliente { Id = cliente.Id }, Proprietario = new Cliente { Id = cliente.Id }, TipoContrato = new TipoContrato { Id = tipo.Id }, Imovel = new Imovel { Id = imovel.Id }, ObjetoContrato = new ObjetoContrato { Id = objeto.Id }, ModalidadeContrato = new ModalidadeContrato { Id = modalidade.Id }, PrazoMeses = 1, Vencimento = 5 };
            await using var ctx = new ImobContext(options);
            await Assert.ThrowsAsync<Exception>(() => new ContratoController(ctx, new FakeAsaas()).Update(contrato.Id, alterado));
            await using var verificacao = new ImobContext(options);
            var salvo = await verificacao.Contratos.SingleAsync();
            Assert.Equal("Original", salvo.Nome); Assert.Equal(100, salvo.ValorContrato); Assert.Empty(await verificacao.Cobrancas.ToListAsync());
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    [SqlServerFact]
    public async Task AtualizacaoAguardaBloqueioGeracaoEObservaHistoricoConfirmado()
    {
        var cs = new SqlConnectionStringBuilder { DataSource = Environment.GetEnvironmentVariable("IMOB_TEST_SQL_SERVER"), InitialCatalog = "ImobTesteCobranca_" + Guid.NewGuid().ToString("N"), IntegratedSecurity = true, TrustServerCertificate = true }.ConnectionString;
        var options = new DbContextOptionsBuilder<ImobContext>().UseSqlServer(cs).Options;
        await using var db = new ImobContext(options);
        try
        {
            await db.Database.MigrateAsync();
            var contrato = new Contrato { Nome = "Original", ValorContrato = 100, Ativo = true };
            db.Contratos.Add(contrato); await db.SaveChangesAsync();
            await using var gerador = new ImobContext(options);
            await using var tx = await gerador.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            await gerador.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Contratos WITH (UPDLOCK, HOLDLOCK) WHERE Id = {contrato.Id}");
            var interceptor = new BloqueioInterceptor();
            var updateOptions = new DbContextOptionsBuilder<ImobContext>().UseSqlServer(cs).AddInterceptors(interceptor).Options;
            await using var atualizador = new ImobContext(updateOptions);
            var update = new ContratoController(atualizador, new FakeAsaas()).Update(contrato.Id, new Contrato { Nome = "Alterado", ValorContrato = 200 });
            await interceptor.Iniciado.Task.WaitAsync(TimeSpan.FromSeconds(15));
            Assert.False(update.IsCompleted);
            gerador.Cobrancas.Add(new Cobranca { Contrato = await gerador.Contratos.SingleAsync(), Pago = true, Ativo = false, Valor = 100 });
            await gerador.SaveChangesAsync(); await tx.CommitAsync();
            Assert.IsType<ConflictObjectResult>(await update.WaitAsync(TimeSpan.FromSeconds(15)));
            await using var verificacao = new ImobContext(options);
            var salvo = await verificacao.Contratos.SingleAsync();
            Assert.Equal("Original", salvo.Nome); Assert.Equal(100, salvo.ValorContrato); Assert.Null(salvo.DataAtualizacao);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    private sealed class BloqueioInterceptor : DbCommandInterceptor
    {
        public TaskCompletionSource Iniciado = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("UPDLOCK")) Iniciado.TrySetResult();
            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    private sealed class FakeAsaas : IAsaasService
    {
        public int Envios;
        public bool FalhaSegura;
        public TaskCompletionSource Iniciada = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Liberar = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public AsaasPaymentResponse Resultado;
        public async Task<AsaasPaymentResponse> CriarCobrancaAsync(AsaasPaymentRequest request)
        {
            Interlocked.Increment(ref Envios);
            if (FalhaSegura) throw new AsaasIntegrationException("Pré-condição falhou", envioComprovadamenteNaoRealizado: true);
            Iniciada.TrySetResult();
            await Liberar.Task;
            throw new HttpRequestException("Resposta perdida");
        }
        public Task<List<AsaasPaymentResponse>> BuscarCobrancasPorReferenciaAsync(string referencia) => Task.FromResult(Resultado == null ? new List<AsaasPaymentResponse>() : new List<AsaasPaymentResponse> { Resultado });
        public Task<AsaasPaymentResponse> AtualizarCobrancaAsync(string id, AsaasPaymentRequest request) => throw new NotImplementedException();
        public Task<AsaasPaymentResponse> CancelarCobrancaAsync(string id) => throw new NotImplementedException();
        public Task<AsaasCustomerResponse> CriarClienteAsync(AsaasCustomerRequest request) => throw new NotImplementedException();
        public Task<AsaasCustomerResponse> AtualizarClienteAsync(string id, AsaasCustomerRequest request) => throw new NotImplementedException();
        public Task DesativarNotificacoesClienteAsync(string id) => throw new NotImplementedException();
    }
}

public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("IMOB_TEST_SQL_SERVER")))
            Skip = "Defina IMOB_TEST_SQL_SERVER para executar testes em banco SQL exclusivo.";
    }
}
