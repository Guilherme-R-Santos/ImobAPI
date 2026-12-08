namespace ImobAPI.Integrations.Reajuste
{
    public class ReajusteOptions
    {
        public bool Habilitado { get; set; }
        public string FusoHorario { get; set; } = "America/Sao_Paulo";
        public int HoraExecucao { get; set; } = 3;
        // Quantos dias antes do aniversário do contrato o reajuste passa a ser tentado.
        public int DiasAntecedencia { get; set; } = 30;
        // Quantos dias após o aniversário ainda é tentado (caso o índice tenha sido publicado depois).
        public int DiasTolerancia { get; set; } = 90;
        public string BaseUrl { get; set; } = "https://api.bcb.gov.br/dados/serie/";
        public int SerieIpca { get; set; } = 433;
        public int SerieIgpm { get; set; } = 189;
    }
}
