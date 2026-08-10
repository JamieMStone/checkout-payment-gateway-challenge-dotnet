using System.Net;
using System.Text;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Moq;

using PaymentGateway.Services;
using PaymentGateway.Services.Models;
using PaymentGateway.Services.Models.Requests;

namespace PaymentGateway.Service.Tests;

public class PaymentProviderClientTests
{
    private readonly FakeHttpMessageHandler _handler;
    private readonly Mock<ILogger<PaymentProviderClient>> _mockLogger;
    private readonly PaymentProviderClient _client;

    public PaymentProviderClientTests()
    {
        _handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                JsonSerializer.Serialize(new { authorized = true, authorization_code = "" }),
                Encoding.UTF8,
                "application/json")
        });
        _mockLogger = new Mock<ILogger<PaymentProviderClient>>();

        var services = new ServiceCollection();
        services.AddHttpClient("PaymentProvider", c => c.BaseAddress = new Uri("http://localhost:8080"))
            .ConfigurePrimaryHttpMessageHandler(() => _handler);
        var provider = services.BuildServiceProvider();
        _client = new PaymentProviderClient(provider.GetRequiredService<IHttpClientFactory>(), _mockLogger.Object);
    }

    [Fact]
    public async Task ProcessPaymentAsync_ReturnsDeserializedResponse_OnSuccess()
    {
        var authorizationCode = Guid.NewGuid().ToString();
        _handler.Responder = _ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                JsonSerializer.Serialize(new { authorized = true, authorization_code = authorizationCode }),
                Encoding.UTF8,
                "application/json")
        };

        var result = await _client.ProcessPaymentAsync(CreateRequest());

        Assert.True(result.Authorized);
        Assert.Equal(authorizationCode, result.AuthorizationCode);
    }

    [Fact]
    public async Task ProcessPaymentAsync_SendsRequest_AsSnakeCaseJson_ToPaymentsEndpoint()
    {
        HttpRequestMessage? capturedRequest = null;
        string? capturedBody = null;
        _handler.Responder = req =>
        {
            capturedRequest = req;
            capturedBody = req.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(new { authorized = true, authorization_code = "" }),
                    Encoding.UTF8,
                    "application/json")
            };
        };

        await _client.ProcessPaymentAsync(CreateRequest());

        Assert.Equal(HttpMethod.Post, capturedRequest!.Method);
        Assert.Equal("/payments", capturedRequest.RequestUri!.AbsolutePath);
        Assert.Contains("\"card_number\"", capturedBody);
        Assert.Contains("\"expiry_date\"", capturedBody);
    }

    [Fact]
    public async Task ProcessPaymentAsync_ThrowsHttpRequestException_WhenResponseIsNotSuccessful()
    {
        _handler.Responder = _ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);

        await Assert.ThrowsAsync<PaymentProviderException>(() => _client.ProcessPaymentAsync(CreateRequest()));

        _mockLogger.VerifyLogError("Payment provider request failed with status code");
    }

    [Fact]
    public async Task ProcessPaymentAsync_ThrowsPaymentProviderException_WhenResponseBodyIsNull()
    {
        _handler.Responder = _ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("null", Encoding.UTF8, "application/json")
        };

        await Assert.ThrowsAsync<PaymentProviderException>(() => _client.ProcessPaymentAsync(CreateRequest()));

        _mockLogger.VerifyLogError("Payment provider response deserialization failed");
    }

    private static PaymentProviderRequest CreateRequest() => new()
    {
        CardNumber = "2222405343248112",
        ExpiryDate = "12/2030",
        Currency = "GBP",
        Amount = 100,
        Cvv = "123"
    };

    private class FakeHttpMessageHandler : HttpMessageHandler
    {
        public Func<HttpRequestMessage, HttpResponseMessage> Responder { get; set; }

        public FakeHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            Responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(Responder(request));
        }
    }
}
