using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Moq;

using PaymentGateway.Api.Controllers;
using PaymentGateway.Core.Enums;
using PaymentGateway.Core.Models.Requests;
using PaymentGateway.Core.Models.Responses;
using PaymentGateway.Services;
using PaymentGateway.TestCommon;

namespace PaymentGateway.Api.Tests;

public class PaymentsControllerTests
{
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly Mock<IPaymentService> _mockPaymentService = new();
    private readonly Mock<ILogger<PaymentsController>> _mockLogger = new();
    private readonly HttpClient _client;

    public PaymentsControllerTests()
    {
        _client = new WebApplicationFactory<PaymentsController>()
            .WithWebHostBuilder(builder =>
                builder.ConfigureServices(services =>
                {
                    services.AddSingleton(_mockPaymentService.Object);
                    services.AddSingleton(_mockLogger.Object);
                }))
            .CreateClient();
    }

    #region Post Endpoint

    [Fact]
    public async Task PostPaymentReturnsOkWhenPaymentProcessedSuccessfully()
    {
        // Arrange
        var paymentRequest = new PostPaymentRequest
        {
            CardNumber = "2222405343248877",
            ExpiryMonth = 12,
            ExpiryYear = DateTime.UtcNow.Year + 1,
            Amount = 1000,
            Currency = "GBP",
            Cvv = "123"
        };

        var successfulPayment = new PostPaymentResponse
        {
            Id = Guid.NewGuid(),
            Status = PaymentStatus.Authorized,
            Amount = paymentRequest.Amount,
            Currency = paymentRequest.Currency,
            ExpiryMonth = paymentRequest.ExpiryMonth,
            ExpiryYear = paymentRequest.ExpiryYear,
            CardNumberLastFour = "8877"
        };

        _mockPaymentService.Setup(s => s.ProcessPaymentAsync(It.IsAny<PostPaymentRequest>()))
            .ReturnsAsync(successfulPayment);

        // Act
        var response = await _client.PostAsJsonAsync("/api/Payments", paymentRequest, _jsonOptions);
        var responsePayment = await response.Content.ReadFromJsonAsync<PostPaymentResponse>(_jsonOptions);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(responsePayment);
        Assert.Equal(PaymentStatus.Authorized, responsePayment!.Status);
    }

    [Fact]
    public async Task PostPaymentReturnsBadRequestWithRejectedStatusWhenServiceRejectsPayment()
    {
        // Arrange
        var paymentRequest = new PostPaymentRequest
        {
            CardNumber = "4111111111111111",
            ExpiryMonth = 12,
            ExpiryYear = DateTime.UtcNow.Year + 1,
            Amount = 1000,
            Currency = "XYZ",
            Cvv = "123"
        };

        var rejectedPayment = new PostPaymentResponse
        {
            Id = Guid.Empty,
            Status = PaymentStatus.Rejected,
            Amount = paymentRequest.Amount,
            Currency = paymentRequest.Currency,
            ExpiryMonth = paymentRequest.ExpiryMonth,
            ExpiryYear = paymentRequest.ExpiryYear,
            CardNumberLastFour = "1111"
        };

        _mockPaymentService.Setup(s => s.RejectPayment(It.IsAny<PostPaymentRequest>()))
            .Returns(rejectedPayment);

        // Act
        var response = await _client.PostAsJsonAsync("/api/Payments", paymentRequest, _jsonOptions);
        var responsePayment = await response.Content.ReadFromJsonAsync<PostPaymentResponse>(_jsonOptions);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull(responsePayment);
        Assert.Equal(PaymentStatus.Rejected, responsePayment!.Status);
        _mockPaymentService.Verify(s => s.ProcessPaymentAsync(It.IsAny<PostPaymentRequest>()), Times.Never);
    }

    [Fact]
    public async Task PostPaymentReturnsServerErrorWhenGenericExceptionThrown()
    {
        // Arrange
        var paymentRequest = new PostPaymentRequest
        {
            CardNumber = "4111111111111111",
            ExpiryMonth = 12,
            ExpiryYear = DateTime.UtcNow.Year + 1,
            Amount = 1000,
            Currency = "GBP",
            Cvv = "123"
        };

        _mockPaymentService.Setup(s => s.ProcessPaymentAsync(It.IsAny<PostPaymentRequest>()))
            .ThrowsAsync(new Exception("Unexpected database error"));

        // Act
        var response = await _client.PostAsJsonAsync("/api/Payments", paymentRequest, _jsonOptions);

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        _mockLogger.VerifyLogError("An unexpected error occurred while processing payment");
    }

    #endregion

    #region Get Endpoint

    [Fact]
    public async Task GetPaymentReturnsPaymentDetailsSuccessfully()
    {
        // Arrange
        var paymentId = Guid.NewGuid();
        var futureExpiry = DateTime.UtcNow.AddYears(1);
        var payment = new PostPaymentResponse
        {
            Id = paymentId,
            Status = PaymentStatus.Authorized,
            ExpiryYear = futureExpiry.Year,
            ExpiryMonth = futureExpiry.Month,
            Amount = 1000,
            CardNumberLastFour = "1111",
            Currency = "GBP"
        };

        _mockPaymentService.Setup(x => x.GetPayment(paymentId))
            .Returns(payment);

        // Act
        var response = await _client.GetAsync($"/api/Payments/{paymentId}");
        var paymentResponse = await response.Content.ReadFromJsonAsync<PostPaymentResponse>(_jsonOptions);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(paymentResponse);
        Assert.Equal(paymentId, paymentResponse!.Id);
        Assert.Equal(PaymentStatus.Authorized, paymentResponse.Status);
        Assert.Equal(1000, paymentResponse.Amount);
    }

    [Fact]
    public async Task Returns404IfPaymentNotFound()
    {
        // Arrange
        _mockPaymentService.Setup(s => s.GetPayment(It.IsAny<Guid>()))
            .Returns(null as PostPaymentResponse);

        // Act
        var response = await _client.GetAsync($"/api/Payments/{Guid.NewGuid()}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetPaymentReturnsServerErrorAndLogsWhenGenericExceptionThrown()
    {
        // Arrange
        _mockPaymentService.Setup(s => s.GetPayment(It.IsAny<Guid>()))
            .Throws(new Exception("Unexpected database error"));

        // Act
        var response = await _client.GetAsync($"/api/Payments/{Guid.NewGuid()}");

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        _mockLogger.VerifyLogError("An unexpected error occurred while retrieving payment");
    }

    #endregion

}