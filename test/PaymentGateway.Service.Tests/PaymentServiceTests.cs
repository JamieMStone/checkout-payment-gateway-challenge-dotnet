using Moq;

using PaymentGateway.Core.Enums;
using PaymentGateway.Core.Models.Requests;
using PaymentGateway.Core.Models.Responses;
using PaymentGateway.Services;
using PaymentGateway.Services.Models.Requests;
using PaymentGateway.Services.Models.Responses;

namespace PaymentGateway.Service.Tests;

public class PaymentServiceTests
{
    private readonly Mock<IPaymentsRepository> _paymentsRepository = new();
    private readonly Mock<IPaymentProviderClient> _paymentProviderClient = new();
    private readonly PaymentService _sut;

    public PaymentServiceTests()
    {
        _sut = new PaymentService(_paymentsRepository.Object, _paymentProviderClient.Object);
    }

    [Fact]
    public async Task ProcessPaymentAsync_ReturnsAuthorizedResponse_WithCorrectValues_WhenProviderAuthorizesPayment()
    {
        var request = CreateRequest(cardNumber: "2222405343248877");
        _paymentProviderClient
            .Setup(c => c.ProcessPaymentAsync(It.IsAny<PaymentProviderRequest>()))
            .ReturnsAsync(new PaymentProviderResponse { Authorized = true, AuthorizationCode = Guid.NewGuid().ToString() });

        var result = await _sut.ProcessPaymentAsync(request);

        Assert.Equal(PaymentStatus.Authorized, result.Status);
        Assert.Equal("8877", result.CardNumberLastFour);
        Assert.Equal(request.ExpiryMonth, result.ExpiryMonth);
        Assert.Equal(request.ExpiryYear, result.ExpiryYear);
        Assert.Equal(request.Currency, result.Currency);
        Assert.Equal(request.Amount, result.Amount);
        Assert.NotEqual(Guid.Empty, result.Id);
    }

    [Fact]
    public async Task ProcessPaymentAsync_PreservesLeadingZeros_InCardNumberLastFour()
    {
        var request = CreateRequest(cardNumber: "2222405343240007");
        _paymentProviderClient
            .Setup(c => c.ProcessPaymentAsync(It.IsAny<PaymentProviderRequest>()))
            .ReturnsAsync(new PaymentProviderResponse { Authorized = true });

        var result = await _sut.ProcessPaymentAsync(request);

        Assert.Equal("0007", result.CardNumberLastFour);
    }

    [Fact]
    public async Task ProcessPaymentAsync_ReturnsDeclinedResponse_WhenProviderDeclinesPayment()
    {
        var request = CreateRequest();
        _paymentProviderClient
            .Setup(c => c.ProcessPaymentAsync(It.IsAny<PaymentProviderRequest>()))
            .ReturnsAsync(new PaymentProviderResponse { Authorized = false });

        var result = await _sut.ProcessPaymentAsync(request);

        Assert.Equal(PaymentStatus.Declined, result.Status);
    }

    [Fact]
    public async Task ProcessPaymentAsync_StoresPaymentInRepository()
    {
        var request = CreateRequest();
        _paymentProviderClient
            .Setup(c => c.ProcessPaymentAsync(It.IsAny<PaymentProviderRequest>()))
            .ReturnsAsync(new PaymentProviderResponse { Authorized = true });

        var result = await _sut.ProcessPaymentAsync(request);

        _paymentsRepository.Verify(r => r.Add(result), Times.Once);
    }

    [Fact]
    public async Task ProcessPaymentAsync_MapsRequestToProviderRequest_WithPaddedExpiryDate()
    {
        var request = CreateRequest(expiryMonth: 3, expiryYear: 2030, currency: "USD", amount: 250, cvv: "456");
        _paymentProviderClient
            .Setup(c => c.ProcessPaymentAsync(It.IsAny<PaymentProviderRequest>()))
            .ReturnsAsync(new PaymentProviderResponse { Authorized = true });

        await _sut.ProcessPaymentAsync(request);

        _paymentProviderClient.Verify(c => c.ProcessPaymentAsync(It.Is<PaymentProviderRequest>(r =>
            r.CardNumber == request.CardNumber &&
            r.ExpiryDate == "03/2030" &&
            r.Currency == "USD" &&
            r.Amount == 250 &&
            r.Cvv == "456")), Times.Once);
    }

    [Fact]
    public void RejectPayment_ReturnsRejectedResponse_WithRequestValuesReturned()
    {
        var request = CreateRequest(cardNumber: "2222405343248877", expiryMonth: 1, expiryYear: 2000);

        var result = _sut.RejectPayment(request);

        Assert.Equal(PaymentStatus.Rejected, result.Status);
        Assert.Equal(Guid.Empty, result.Id);
        Assert.Equal("8877", result.CardNumberLastFour);
        Assert.Equal(request.ExpiryMonth, result.ExpiryMonth);
        Assert.Equal(request.ExpiryYear, result.ExpiryYear);
        Assert.Equal(request.Currency, result.Currency);
        Assert.Equal(request.Amount, result.Amount);
        _paymentProviderClient.Verify(c => c.ProcessPaymentAsync(It.IsAny<PaymentProviderRequest>()), Times.Never);
        _paymentsRepository.Verify(r => r.Add(It.IsAny<PostPaymentResponse>()), Times.Never);
    }

    [Fact]
    public void RejectPayment_DoesNotThrow_WhenCardNumberIsShorterThanFourDigits()
    {
        var request = CreateRequest(cardNumber: "12");

        var result = _sut.RejectPayment(request);

        Assert.Equal(PaymentStatus.Rejected, result.Status);
        Assert.Equal("12", result.CardNumberLastFour);
    }

    [Fact]
    public async Task ProcessPaymentAsync_Allows_LastDayOfExpiryMonth()
    {
        var now = DateTime.UtcNow;
        var request = CreateRequest(expiryMonth: now.Month, expiryYear: now.Year);
        _paymentProviderClient
            .Setup(c => c.ProcessPaymentAsync(It.IsAny<PaymentProviderRequest>()))
            .ReturnsAsync(new PaymentProviderResponse { Authorized = true });

        var result = await _sut.ProcessPaymentAsync(request);

        Assert.Equal(PaymentStatus.Authorized, result.Status);
    }

    [Fact]
    public void GetPayment_DelegatesToRepository()
    {
        var id = Guid.NewGuid();
        var payment = new PostPaymentResponse
        {
            Id = id,
            Status = PaymentStatus.Authorized,
            CardNumberLastFour = "1234",
            ExpiryMonth = 1,
            ExpiryYear = 2030,
            Currency = "GBP",
            Amount = 100
        };
        _paymentsRepository.Setup(r => r.Get(id)).Returns(payment);

        var result = _sut.GetPayment(id);

        Assert.Equal(payment, result);
    }

    private static PostPaymentRequest CreateRequest(
        string cardNumber = "2222405343248112",
        int expiryMonth = 12,
        int expiryYear = 2030,
        string currency = "GBP",
        int amount = 100,
        string cvv = "123") => new()
        {
            CardNumber = cardNumber,
            ExpiryMonth = expiryMonth,
            ExpiryYear = expiryYear,
            Currency = currency,
            Amount = amount,
            Cvv = cvv
        };
}
