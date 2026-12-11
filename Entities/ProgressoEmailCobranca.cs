using System.ComponentModel.DataAnnotations;

namespace ImobAPI.Entities
{
    public class ProgressoEmailCobranca
    {
        [Key, MaxLength(32)]
        public string Tipo { get; set; }
        public DateTime UltimaReferencia { get; set; }
    }
}
