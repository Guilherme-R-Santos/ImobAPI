using System.Net;
using System.Text;
using ImobAPI.Integrations.Asaas;
using ImobAPI.Integrations.Asaas.Models;
using Xunit;

namespace ImobAPI.Tests;

public class AsaasServiceCriacaoTests
{
    [Fact]
    public async Task FalhaAoDesativarNotificacoesNaoEnviaCobranca()
    {
        var handler = new Handler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://example.test/v3/") };
        var service = new AsaasService(client);

        var erro = await Assert.ThrowsAsync<AsaasIntegrationException>(() => service.CriarCobrancaAsync(new AsaasPaymentRequest { Customer = "cus_1" }));

        Assert.True(erro.EnvioComprovadamenteNaoRealizado);
        Assert.Equal(1, handler.Chamadas);
    }

    [Fact]
    public async Task ErroAposPostNaoETratadoComoFalhaComprovadamenteSegura()
    {
        var handler = new Handler(request => request.Method == HttpMethod.Put
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"notificationDisabled\":true}", Encoding.UTF8, "application/json") }
            : new HttpResponseMessage(HttpStatusCode.InternalServerError));
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://example.test/v3/") };
        var service = new AsaasService(client);

        var erro = await Assert.ThrowsAsync<AsaasIntegrationException>(() => service.CriarCobrancaAsync(new AsaasPaymentRequest { Customer = "cus_1" }));

        Assert.False(erro.EnvioComprovadamenteNaoRealizado);
        Assert.Equal(2, handler.Chamadas);
    }

    private sealed class Handler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _resposta;
        public int Chamadas { get; private set; }
        public Handler(Func<HttpRequestMessage, HttpResponseMessage> resposta) => _resposta = resposta;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Chamadas++;
            return Task.FromResult(_resposta(request));
        }
    }
}
