namespace ImobAPI.Entities
{
    public class ReajusteAluguel
    {
        public int Id { get; set; }
        public int ContratoId { get; set; }
        public DateTime DataBase { get; set; }
        public decimal PercentualIpca { get; set; }
        public decimal PercentualIgpm { get; set; }
        public string IndiceAplicado { get; set; }
        public decimal PercentualAplicado { get; set; }
        public decimal ValorContratoAnterior { get; set; }
        public decimal ValorContratoNovo { get; set; }
        public int CobrancasReajustadas { get; set; }
        public int CobrancasComErroAsaas { get; set; }
        public DateTime DataExecucao { get; set; }
    }
}
