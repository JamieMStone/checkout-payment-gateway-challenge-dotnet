using System.Net.Http.Headers;
using System.Text.Json;

using PaymentGateway.Api.Models.Requests;

namespace PaymentGateway.Api.Services
{
    public interface IPaymentProviderClient
    {
        Task<bool> ProcessPaymentAsync(PaymentProviderRequest postPaymentRequest);
    }

    public class PaymentProviderClient : IPaymentProviderClient
    {
        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        };

        private readonly HttpClient _httpClient;

        public PaymentProviderClient(IHttpClientFactory httpClientFactory)
        {
            _httpClient = httpClientFactory.CreateClient("PaymentProvider");
        }

        public async Task<bool> ProcessPaymentAsync(PaymentProviderRequest paymentProviderRequest)
        {
            using var requestStream = new MemoryStream();
            await JsonSerializer.SerializeAsync(requestStream, paymentProviderRequest, SerializerOptions);
            requestStream.Position = 0;

            using var content = new StreamContent(requestStream);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

            using var httpResponse = await _httpClient.PostAsync("/payments", content);

            return httpResponse.IsSuccessStatusCode;
        }
    }
}
