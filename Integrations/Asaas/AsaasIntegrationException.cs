using ImobAPI.Integrations.Asaas.Models;

namespace ImobAPI.Integrations.Asaas
{
    public class AsaasIntegrationException : Exception
    {
        public int? StatusCode { get; }
        public bool EnvioComprovadamenteNaoRealizado { get; }
        public List<AsaasError> Errors { get; }

        public AsaasIntegrationException(string message, int? statusCode = null, List<AsaasError> errors = null, bool envioComprovadamenteNaoRealizado = false)
            : base(message)
        {
            StatusCode = statusCode;
            EnvioComprovadamenteNaoRealizado = envioComprovadamenteNaoRealizado;
            Errors = errors ?? new List<AsaasError>();
        }
    }
}
