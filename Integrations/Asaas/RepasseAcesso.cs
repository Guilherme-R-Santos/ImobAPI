namespace ImobAPI.Integrations.Asaas
{
    public static class RepasseAcesso
    {
        public static bool TentarObterConfiguracao(IConfiguration configuration, out Uri baseUrl, out string apiKey)
        {
            baseUrl = null;
            apiKey = configuration["Asaas:ApiKey"];
            var url = configuration["Asaas:BaseUrl"];
            if (!bool.TryParse(configuration["Asaas:RepassesHabilitados"], out var habilitado) || !habilitado ||
                string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrEmpty(url)) return false;

            var sandbox = UrlExata(url, "https://api-sandbox.asaas.com/v3") ||
                UrlExata(url, "https://sandbox.asaas.com/api/v3");
            var producao = UrlExata(url, "https://api.asaas.com/v3") &&
                bool.TryParse(configuration["Asaas:RepassesProducaoHabilitados"], out var producaoHabilitada) && producaoHabilitada;
            if (!sandbox && !producao) return false;

            baseUrl = new Uri(url.EndsWith('/') ? url : url + "/", UriKind.Absolute);
            return true;
        }

        public static void ConfigurarCliente(HttpClient client, IConfiguration configuration)
        {
            if (!TentarObterConfiguracao(configuration, out var baseUrl, out var apiKey))
                throw new InvalidOperationException("Configuração de repasses Asaas inválida ou desabilitada.");
            client.BaseAddress = baseUrl;
            client.DefaultRequestHeaders.Add("access_token", apiKey);
            client.DefaultRequestHeaders.Add("User-Agent", "ImobAPI");
        }

        private static bool UrlExata(string url, string permitida) =>
            string.Equals(url, permitida, StringComparison.Ordinal) ||
            string.Equals(url, permitida + "/", StringComparison.Ordinal);
    }
}
