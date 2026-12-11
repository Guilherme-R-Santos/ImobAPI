using System.Security.Claims;
using ImobAPI.Context;
using ImobAPI.Controllers;
using ImobAPI.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ImobAPI.Tests;

public class MonitoramentoIntegracoesTests
{
    [Fact]
    public async Task RestringeConsultaAAdministradoresAtivos()
    {
        using var context = CriarContexto();
        var controller = CriarController(context, 1);
        var result = await controller.Obter(CancellationToken.None);
        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task RetornaSomentePendenciasParaAdministrador()
    {
        using var context = CriarContexto();
        context.Usuarios.Add(new Usuario { Id = 1, Nome = "Administrador", Login = "administrador", Email = "teste@example.com", Senha = "hash", Ativo = true,
            Tipo = new TipoUsuario { Nome = "Administrador", Ativo = true } });
        context.EventosWebhookAsaas.Add(new EventoWebhookAsaas { IdEventoAsaas = "evt_1", Tipo = "PAYMENT_RECEIVED", Payload = "{}", RecebidoEmUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) });
        context.EventosWebhookAsaas.Add(new EventoWebhookAsaas { IdEventoAsaas = "evt_2", Tipo = "PAYMENT_RECEIVED", Payload = "{}", ProcessadoEmUtc = DateTime.UtcNow });
        context.Repasses.Add(new Repasse { Status = "INCERTO", Origem = "MANUAL", DadosDestino = "{}", ReferenciaExterna = "ref_1" });
        context.Repasses.Add(new Repasse { Status = "DONE", Origem = "MANUAL", DadosDestino = "{}", ReferenciaExterna = "ref_2" });
        context.EnviosCobrancaEmail.Add(new EnvioCobrancaEmail { Tipo = "Mensal", Situacao = "FalhaOuIncerto" });
        context.EnviosCobrancaEmail.Add(new EnvioCobrancaEmail { Tipo = "Mensal", Situacao = "Enviado" });
        context.ProgressosEmailCobranca.Add(new ProgressoEmailCobranca { Tipo = "Mensal", UltimaReferencia = new DateTime(2026, 1, 1) });
        await context.SaveChangesAsync();
        var controller = CriarController(context, 1);

        var result = Assert.IsType<OkObjectResult>(await controller.Obter(CancellationToken.None));
        var json = System.Text.Json.JsonSerializer.Serialize(result.Value);
        using var document = System.Text.Json.JsonDocument.Parse(json);
        Assert.Equal(1, document.RootElement.GetProperty("webhookAsaas").GetProperty("pendentes").GetInt32());
        Assert.Single(document.RootElement.GetProperty("repasses").EnumerateArray());
        Assert.Single(document.RootElement.GetProperty("emails").EnumerateArray());
        Assert.Equal("INCERTO", document.RootElement.GetProperty("repasses")[0].GetProperty("status").GetString());
        Assert.Equal("FalhaOuIncerto", document.RootElement.GetProperty("emails")[0].GetProperty("situacao").GetString());
        Assert.Equal("Mensal", document.RootElement.GetProperty("progressoEmails")[0].GetProperty("tipo").GetString());
        Assert.Equal("no-store", controller.Response.Headers.CacheControl.ToString());
    }

    [Fact]
    public async Task RetornaListaVaziaQuandoNaoHaPendencias()
    {
        using var context = CriarContexto();
        context.Usuarios.Add(new Usuario { Id = 1, Nome = "Administrador", Login = "administrador", Email = "teste@example.com", Senha = "hash", Ativo = true,
            Tipo = new TipoUsuario { Nome = "Administrador", Ativo = true } });
        await context.SaveChangesAsync();
        var controller = CriarController(context, 1);

        var result = Assert.IsType<OkObjectResult>(await controller.Obter(CancellationToken.None));
        using var document = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(result.Value));
        Assert.Equal(0, document.RootElement.GetProperty("webhookAsaas").GetProperty("pendentes").GetInt32());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, document.RootElement.GetProperty("webhookAsaas").GetProperty("recebidoMaisAntigoEmUtc").ValueKind);
        Assert.Empty(document.RootElement.GetProperty("repasses").EnumerateArray());
        Assert.Empty(document.RootElement.GetProperty("emails").EnumerateArray());
    }

    private static ImobContext CriarContexto() => new(new DbContextOptionsBuilder<ImobContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static MonitoramentoIntegracoesController CriarController(ImobContext context, int usuarioId)
    {
        var http = new DefaultHttpContext();
        http.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("id", usuarioId.ToString()) }, "test"));
        return new MonitoramentoIntegracoesController(context) { ControllerContext = new ControllerContext { HttpContext = http } };
    }
}
