using PaymentGateway.Api.Models;
using PaymentGateway.Api.Models.Responses;
using PaymentGateway.Api.Services;

namespace PaymentGateway.Service.Tests;

public class PaymentsRepositoryTests
{
    private readonly PaymentsRepository _sut;

    public PaymentsRepositoryTests()
    {
        _sut = new PaymentsRepository();
    }

    [Fact]
    public void Add_StoresPayment_SoItCanBeRetrievedById()
    {
        var payment = CreatePayment();

        _sut.Add(payment);

        var result = _sut.Get(payment.Id);
        Assert.Equal(payment, result);
    }

    [Fact]
    public void Get_ReturnsNull_WhenPaymentDoesNotExist()
    {
        var result = _sut.Get(Guid.NewGuid());

        Assert.Null(result);
    }

    private static PostPaymentResponse CreatePayment() => new()
    {
        Id = Guid.NewGuid(),
        Status = PaymentStatus.Authorized,
        CardNumberLastFour = "1234",
        ExpiryMonth = 12,
        ExpiryYear = 2030,
        Currency = "GBP",
        Amount = 100
    };
}
