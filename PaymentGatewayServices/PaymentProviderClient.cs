using System.Net.Http.Headers;
using System.Text.Json;

using PaymentGateway.Api.Models.Requests;
using PaymentGateway.Services.Models;
using PaymentGateway.Services.Models.Responses;

namespace PaymentGateway.Api.Services
{
    public interface IPaymentProviderClient
    {
        Task<PaymentProviderResponse> ProcessPaymentAsync(PaymentProviderRequest postPaymentRequest);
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

        public async Task<PaymentProviderResponse> ProcessPaymentAsync(PaymentProviderRequest paymentProviderRequest)
        {
            using var requestStream = new MemoryStream();
            await JsonSerializer.SerializeAsync(requestStream, paymentProviderRequest, SerializerOptions);
            requestStream.Position = 0;

            using var content = new StreamContent(requestStream);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

            using var httpResponse = await _httpClient.PostAsync("/payments", content);

            if (!httpResponse.IsSuccessStatusCode)
            {
                throw new PaymentProviderException($"Payment provider request failed with status code: {httpResponse.StatusCode}");
            }

            var serializedResponse = JsonSerializer.Deserialize<PaymentProviderResponse>(await httpResponse.Content.ReadAsStreamAsync(), SerializerOptions);

            if (serializedResponse == null)
            {
                // Do not expose response content, it may contain sensitive information. Throw a generic exception.
                throw new PaymentProviderException($"Payment provider response deserialization failed");
            }

            return serializedResponse;
        }
    }
}
