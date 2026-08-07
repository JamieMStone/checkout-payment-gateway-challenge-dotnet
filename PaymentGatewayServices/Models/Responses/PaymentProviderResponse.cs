namespace PaymentGateway.Services.Models.Responses
{
    public class PaymentProviderResponse
    {
        public bool Authorized { get; set; }

        public string AuthorizationCode { get; set; } = "";
    }
}
