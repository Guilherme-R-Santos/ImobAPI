using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace ImobAPI.Integrations.Reajuste
{
    public class BancoCentralIndicesService
    {
        private readonly HttpClient _http;
        private readonly ReajusteOptions _options;

        public BancoCentralIndicesService(HttpClient http, IOptions<ReajusteOptions> options)
        {
            _http = http;
            _options = options.Value;
        }

        public Task<decimal?> AcumuladoIpcaAsync(DateTime mesFinal, CancellationToken ct) => AcumuladoAsync(_options.SerieIpca, mesFinal, ct);
        public Task<decimal?> AcumuladoIgpmAsync(DateTime mesFinal, CancellationToken ct) => AcumuladoAsync(_options.SerieIgpm, mesFinal, ct);

        // Variação composta (em %) dos 12 meses terminando em mesFinal; null se a série ainda não tem os 12 meses.
        private async Task<decimal?> AcumuladoAsync(int serie, DateTime mesFinal, CancellationToken ct)
        {
            var fim = new DateTime(mesFinal.Year, mesFinal.Month, 1);
            var inicio = fim.AddMonths(-11);
            var url = $"{_options.BaseUrl.TrimEnd('/')}/bcdata.sgs.{serie}/dados?formato=json&dataInicial={inicio:dd/MM/yyyy}&dataFinal={fim.AddMonths(1).AddDays(-1):dd/MM/yyyy}";
            var itens = await _http.GetFromJsonAsync<List<ValorSerie>>(url, ct) ?? new();

            var porMes = itens
                .Select(i => (Data: DateTime.ParseExact(i.Data, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                              Valor: decimal.Parse(i.Valor, CultureInfo.InvariantCulture)))
                .GroupBy(i => new DateTime(i.Data.Year, i.Data.Month, 1))
                .ToDictionary(g => g.Key, g => g.Last().Valor);

            decimal fator = 1m;
            for (var mes = inicio; mes <= fim; mes = mes.AddMonths(1))
            {
                if (!porMes.TryGetValue(mes, out var variacao)) return null;
                fator *= 1 + variacao / 100m;
            }
            return Math.Round((fator - 1m) * 100m, 4);
        }

        private class ValorSerie
        {
            [JsonPropertyName("data")] public string Data { get; set; }
            [JsonPropertyName("valor")] public string Valor { get; set; }
        }
    }
}
