using ImobAPI.Context;
using ImobAPI.Controllers;
using ImobAPI.Integrations.Asaas.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ImobAPI.Tests;

public class AsaasWebhookControllerTests
{
    private const string WebhookToken = "local-test-webhook-token";

    [Fact]
    public async Task ReceberPersistsValidEventBeforeReturningOk()
    {
        using var context = CriarContexto();
        var controller = CriarController(context, WebhookToken);
        controller.HttpContext.Request.Headers["asaas-access-token"] = WebhookToken;

        var result = await controller.Receber(new AsaasWebhookRequest
        {
            Id = "evt_payment_received",
            Event = "PAYMENT_RECEIVED",
            Payment = new AsaasWebhookPayment { Id = "pay_123", Status = "RECEIVED" }
        }, CancellationToken.None);

        Assert.IsType<OkResult>(result);
        var evento = Assert.Single(context.EventosWebhookAsaas);
        Assert.Equal("evt_payment_received", evento.IdEventoAsaas);
        Assert.Equal("PAYMENT_RECEIVED", evento.Tipo);
        Assert.Equal("pay_123", evento.IdCobrancaAsaas);
        Assert.Null(evento.ProcessadoEmUtc);
    }

    [Fact]
    public async Task ReceberRejectsInvalidTokenWithoutPersistingEvent()
    {
        using var context = CriarContexto();
        var controller = CriarController(context, WebhookToken);
        controller.HttpContext.Request.Headers["asaas-access-token"] = "wrong-token";

        var result = await controller.Receber(CriarEventoValido(), CancellationToken.None);

        Assert.IsType<UnauthorizedResult>(result);
        Assert.Empty(context.EventosWebhookAsaas);
    }

    [Fact]
    public async Task ReceberRejectsPaymentEventWithoutPaymentId()
    {
        using var context = CriarContexto();
        var controller = CriarController(context, WebhookToken);
        controller.HttpContext.Request.Headers["asaas-access-token"] = WebhookToken;

        var result = await controller.Receber(new AsaasWebhookRequest
        {
            Id = "evt_missing_payment",
            Event = "PAYMENT_RECEIVED",
            Payment = new AsaasWebhookPayment()
        }, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(context.EventosWebhookAsaas);
    }

    [Fact]
    public async Task ReceberReturnsUnavailableWhenWebhookTokenIsNotConfigured()
    {
        using var context = CriarContexto();
        var controller = CriarController(context, null);

        var result = await controller.Receber(CriarEventoValido(), CancellationToken.None);

        Assert.Equal(503, Assert.IsType<StatusCodeResult>(result).StatusCode);
        Assert.Empty(context.EventosWebhookAsaas);
    }

    private static AsaasWebhookRequest CriarEventoValido() => new()
    {
        Id = "evt_payment_received",
        Event = "PAYMENT_RECEIVED",
        Payment = new AsaasWebhookPayment { Id = "pay_123", Status = "RECEIVED" }
    };

    private static ImobContext CriarContexto()
    {
        var options = new DbContextOptionsBuilder<ImobContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ImobContext(options);
    }

    private static AsaasWebhookController CriarController(ImobContext context, string token)
    {
        var settings = new Dictionary<string, string>();
        if (token != null) settings["Asaas:WebhookToken"] = token;
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var controller = new AsaasWebhookController(context, configuration, NullLogger<AsaasWebhookController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        return controller;
    }
}
