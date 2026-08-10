using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.AspNetCore.Mvc.Testing;

using PaymentGateway.Core.Enums;
using PaymentGateway.Core.Models.Requests;
using PaymentGateway.Core.Models.Responses;

using Xunit;

namespace PaymentGateway.Api.E2ETests;

// Requires the bank simulator to be running, use docker compose
public class PaymentsE2ETests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public PaymentsE2ETests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    private static PostPaymentRequest CreateValidRequest() => new()
    {
        CardNumber = "2222405343248877",
        ExpiryMonth = 12,
        ExpiryYear = DateTime.UtcNow.Year + 1,
        Amount = 1000,
        Currency = "GBP",
        Cvv = "123"
    };

    [Fact]
    public async Task PostPayment_WithValidRequest_IsAuthorized()
    {
        var request = CreateValidRequest();

        var response = await _client.PostAsJsonAsync("/api/Payments", request, _jsonOptions);
        var payment = await response.Content.ReadFromJsonAsync<PostPaymentResponse>(_jsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(payment);
        Assert.Equal(PaymentStatus.Authorized, payment!.Status);
    }

    [Fact]
    public async Task PostPayment_WithInvalidExpiryDate_IsRejected()
    {
        var request = CreateValidRequest();
        request.ExpiryMonth = 1;
        request.ExpiryYear = 2000;

        var response = await _client.PostAsJsonAsync("/api/Payments", request, _jsonOptions);
        var payment = await response.Content.ReadFromJsonAsync<PostPaymentResponse>(_jsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull(payment);
        Assert.Equal(PaymentStatus.Rejected, payment!.Status);
    }

    [Fact]
    public async Task PostPayment_WithNonPositiveAmount_IsRejected()
    {
        var request = CreateValidRequest();
        request.Amount = 0;

        var response = await _client.PostAsJsonAsync("/api/Payments", request, _jsonOptions);
        var payment = await response.Content.ReadFromJsonAsync<PostPaymentResponse>(_jsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull(payment);
        Assert.Equal(PaymentStatus.Rejected, payment!.Status);
    }

    [Fact]
    public async Task PostPayment_WithAlphanumericCardNumber_IsRejected()
    {
        var request = CreateValidRequest();
        request.CardNumber = "22224053432A8877";

        var response = await _client.PostAsJsonAsync("/api/Payments", request, _jsonOptions);
        var payment = await response.Content.ReadFromJsonAsync<PostPaymentResponse>(_jsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull(payment);
        Assert.Equal(PaymentStatus.Rejected, payment!.Status);
    }

    [Fact]
    public async Task PostThenGetPayment_ReturnsTheSamePayment()
    {
        var request = CreateValidRequest();

        var postResponse = await _client.PostAsJsonAsync("/api/Payments", request, _jsonOptions);
        var created = await postResponse.Content.ReadFromJsonAsync<PostPaymentResponse>(_jsonOptions);
        Assert.NotNull(created);

        var getResponse = await _client.GetAsync($"/api/Payments/{created!.Id}");
        var fetched = await getResponse.Content.ReadFromJsonAsync<PostPaymentResponse>(_jsonOptions);

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.NotNull(fetched);
        Assert.Equal(created.Id, fetched!.Id);
        Assert.Equal(created.Status, fetched.Status);
    }

    [Fact]
    public async Task GetPayment_WithUnknownId_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/api/Payments/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
