namespace PaymentGateway.Services.Models
{
    public class PaymentProviderException(string message) : Exception(message)
    {
    }
}