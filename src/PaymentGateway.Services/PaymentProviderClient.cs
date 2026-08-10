using System.Net.Http.Headers;
using System.Text.Json;

using Microsoft.Extensions.Logging;

using PaymentGateway.Services.Models;
using PaymentGateway.Services.Models.Requests;
using PaymentGateway.Services.Models.Responses;

namespace PaymentGateway.Services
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
        private readonly ILogger<PaymentProviderClient> _logger;

        public PaymentProviderClient(IHttpClientFactory httpClientFactory, ILogger<PaymentProviderClient> logger)
        {
            _httpClient = httpClientFactory.CreateClient("PaymentProvider");
            _logger = logger;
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
                var exception = new PaymentProviderException($"Payment provider request failed with status code: {httpResponse.StatusCode}");
                _logger.LogError(exception, "Payment provider request failed with status code: {StatusCode}", httpResponse.StatusCode);
                throw exception;
            }

            var serializedResponse = JsonSerializer.Deserialize<PaymentProviderResponse>(await httpResponse.Content.ReadAsStreamAsync(), SerializerOptions);

            if (serializedResponse == null)
            {
                // Do not expose response content in the exception object, it may contain sensitive information. Throw a generic exception.
                var exception = new PaymentProviderException($"Payment provider response deserialization failed");
                _logger.LogError(exception, "Payment provider response deserialization failed");
                throw exception;
            }

            return serializedResponse;
        }
    }
}
