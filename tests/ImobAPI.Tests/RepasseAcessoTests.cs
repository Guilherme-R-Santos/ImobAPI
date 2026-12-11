using System.Security.Claims;
using ImobAPI.Context;
using ImobAPI.Controllers;
using ImobAPI.Entities;
using ImobAPI.Integrations.Asaas;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ImobAPI.Tests;

public class RepasseAcessoTests
{
    private const string Producao = "https://api.asaas.com/v3";
    private const string Sandbox = "https://api-sandbox.asaas.com/v3";

    [Theory]
    [InlineData(null, null, false)]
    [InlineData("false", "false", false)]
    [InlineData("false", "true", false)]
    [InlineData("true", null, false)]
    [InlineData("true", "false", false)]
    [InlineData("true", "invalid", false)]
    [InlineData("invalid", "true", false)]
    [InlineData("true", "true", true)]
    public void ProducaoExigeDuasAutorizacoes(string geral, string producao, bool permitido)
    {
        var config = Configurar(Producao, geral, producao);
        var service = new RepasseService(null, config, null, NullLogger<RepasseService>.Instance);
        Assert.Equal(permitido, service.Habilitado());
        Assert.Equal(permitido, RepasseAcesso.TentarObterConfiguracao(config, out _, out _));
    }

    [Theory]
    [InlineData("https://api-sandbox.asaas.com/v3")]
    [InlineData("https://api-sandbox.asaas.com/v3/")]
    [InlineData("https://sandbox.asaas.com/api/v3")]
    [InlineData("https://sandbox.asaas.com/api/v3/")]
    public void SandboxNaoExigeAutorizacaoDeProducao(string url)
    {
        Assert.True(RepasseAcesso.TentarObterConfiguracao(Configurar(url, "true", null), out _, out _));
        Assert.False(RepasseAcesso.TentarObterConfiguracao(Configurar(url, "false", "true"), out _, out _));
    }

    [Theory]
    [InlineData("https://api.asaas.com/v3")]
    [InlineData("https://api.asaas.com/v3/")]
    public void ProducaoAceitaSomenteUrlOficial(string url)
    {
        var config = Configurar(url, "true", "true");
        Assert.True(RepasseAcesso.TentarObterConfiguracao(config, out var endereco, out _));
        Assert.Equal("https://api.asaas.com/v3/", endereco.AbsoluteUri);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("http://api.asaas.com/v3")]
    [InlineData("https://API.asaas.com/v3")]
    [InlineData("https://api.asaas.com/V3")]
    [InlineData("https://api.asaas.com:443/v3")]
    [InlineData("https://api.asaas.com:444/v3")]
    [InlineData("https://api.asaas.com/v3//")]
    [InlineData("https://api.asaas.com/v3/transfers")]
    [InlineData("https://api.asaas.com/v3/../v3")]
    [InlineData("https://api.asaas.com/%76%33")]
    [InlineData("https://api.asaas.com/v3?x=1")]
    [InlineData("https://api.asaas.com/v3?")]
    [InlineData("https://api.asaas.com/v3#")]
    [InlineData("https://user@api.asaas.com/v3")]
    [InlineData("https://api.asaas.com.evil.example/v3")]
    [InlineData("https://api.asaas.com./v3")]
    [InlineData(" https://api.asaas.com/v3")]
    [InlineData("https://api.asaas.com/v3\n")]
    [InlineData("https://api-sandbox.asaas.com/v3/../v3")]
    public void UrlsNaoCanonicasSaoRejeitadas(string url)
    {
        Assert.False(RepasseAcesso.TentarObterConfiguracao(Configurar(url, "true", "true"), out _, out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ChaveAusenteBloqueiaTodosAmbientes(string chave)
    {
        Assert.False(RepasseAcesso.TentarObterConfiguracao(Configurar(Producao, "true", "true", chave), out _, out _));
        Assert.False(RepasseAcesso.TentarObterConfiguracao(Configurar(Sandbox, "true", "true", chave), out _, out _));
    }

    [Fact]
    public void ClienteRevalidaConfiguracaoAntesDeReceberDestinoECredencial()
    {
        var config = Configurar(Producao, "true", "true");
        Assert.True(RepasseAcesso.TentarObterConfiguracao(config, out _, out _));
        config["Asaas:RepassesProducaoHabilitados"] = "false";
        using var client = new HttpClient();
        Assert.Throws<InvalidOperationException>(() => RepasseAcesso.ConfigurarCliente(client, config));
        Assert.Null(client.BaseAddress);
        Assert.False(client.DefaultRequestHeaders.Contains("access_token"));
    }

    [Fact]
    public void ClienteUsaExatamenteOAmbienteValidado()
    {
        using var client = new HttpClient();
        RepasseAcesso.ConfigurarCliente(client, Configurar(Producao, "true", "true"));
        Assert.Equal("https://api.asaas.com/v3/", client.BaseAddress.AbsoluteUri);
        Assert.Equal("test-key", Assert.Single(client.DefaultRequestHeaders.GetValues("access_token")));
        Assert.Equal("https://api.asaas.com/v3/transfers", new Uri(client.BaseAddress, "transfers").AbsoluteUri);
    }

    [Fact]
    public async Task RotasDeAlteracaoEConciliacaoBloqueiamProducaoSemAutorizacao()
    {
        var options = new DbContextOptionsBuilder<ImobContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new ImobContext(options);
        context.Usuarios.Add(new Usuario { Id = 1, Ativo = true, Nome = "Admin", Login = "admin", Email = "admin@example.com", Senha = "test", Tipo = new TipoUsuario { Nome = "Administrador", Ativo = true } });
        await context.SaveChangesAsync();
        var service = new RepasseService(context, Configurar(Producao, "true", "false"), null, NullLogger<RepasseService>.Instance);
        var controller = new RepasseController(context, service, null)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("id", "1") }, "test")) } }
        };

        var manual = await controller.Manual(new RepasseController.SolicitacaoRepasse(), CancellationToken.None);
        var retomar = await controller.RetomarNaoEnviados(1, CancellationToken.None);
        var conciliar = await controller.Conciliar(1, new RepasseController.Conciliacao(), CancellationToken.None);
        Assert.Equal(503, Assert.IsType<ObjectResult>(manual).StatusCode);
        Assert.Equal(503, Assert.IsType<ObjectResult>(retomar).StatusCode);
        Assert.Equal(503, Assert.IsType<ObjectResult>(conciliar).StatusCode);
        Assert.Empty(context.Repasses);
    }

    private static IConfigurationRoot Configurar(string url, string geral, string producao, string chave = "test-key") =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string>
        {
            ["Asaas:BaseUrl"] = url,
            ["Asaas:ApiKey"] = chave,
            ["Asaas:RepassesHabilitados"] = geral,
            ["Asaas:RepassesProducaoHabilitados"] = producao
        }).Build();
}
