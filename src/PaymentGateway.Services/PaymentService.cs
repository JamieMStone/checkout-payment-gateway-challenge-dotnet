using PaymentGateway.Core.Enums;
using PaymentGateway.Core.Models.Requests;
using PaymentGateway.Core.Models.Responses;
using PaymentGateway.Services.Models.Requests;

namespace PaymentGateway.Services
{

    public interface IPaymentService
    {
        Task<PostPaymentResponse> ProcessPaymentAsync(PostPaymentRequest postPaymentRequest);
        PostPaymentResponse? GetPayment(Guid id);
        PostPaymentResponse RejectPayment(PostPaymentRequest postPaymentRequest);
    }

    public class PaymentService : IPaymentService
    {

        public IPaymentsRepository _PaymentsRepository;
        public IPaymentProviderClient _PaymentProviderClient;

        public PaymentService(IPaymentsRepository paymentsRepository,
            IPaymentProviderClient paymentProviderClient)
        {
            _PaymentsRepository = paymentsRepository;
            _PaymentProviderClient = paymentProviderClient;
        }

        public PostPaymentResponse? GetPayment(Guid id)
        {
            return _PaymentsRepository.Get(id);
        }

        public async Task<PostPaymentResponse> ProcessPaymentAsync(PostPaymentRequest postPaymentRequest)
        {
            if (!IsExpiryInFuture(postPaymentRequest.ExpiryMonth, postPaymentRequest.ExpiryYear))
            {
                throw new ArgumentException("Card expiry date must be in the future.");
            }

            var response = await _PaymentProviderClient.ProcessPaymentAsync(MapToProviderRequest(postPaymentRequest));

            var paymentResponse = new PostPaymentResponse
            {
                Id = Guid.NewGuid(),
                Status = response.Authorized ? PaymentStatus.Authorized : PaymentStatus.Declined,
                CardNumberLastFour = postPaymentRequest.CardNumber[^4..],
                ExpiryMonth = postPaymentRequest.ExpiryMonth,
                ExpiryYear = postPaymentRequest.ExpiryYear,
                Currency = postPaymentRequest.Currency,
                Amount = postPaymentRequest.Amount
            };

            _PaymentsRepository.Add(paymentResponse);

            return paymentResponse;
        }

        private static bool IsExpiryInFuture(int expiryMonth, int expiryYear)
        {
            var expiry = new DateOnly(expiryYear, expiryMonth, 1).AddMonths(1).AddDays(-1);
            return expiry >= DateOnly.FromDateTime(DateTime.UtcNow);
        }

        public PostPaymentResponse RejectPayment(PostPaymentRequest postPaymentRequest)
        {
            return new PostPaymentResponse
            {
                Id = Guid.Empty,
                Status = PaymentStatus.Rejected,
                CardNumberLastFour = GetLastFourDigitsOrEmpty(postPaymentRequest.CardNumber),
                ExpiryMonth = postPaymentRequest.ExpiryMonth,
                ExpiryYear = postPaymentRequest.ExpiryYear,
                Currency = postPaymentRequest.Currency,
                Amount = postPaymentRequest.Amount
            };
        }

        private static string GetLastFourDigitsOrEmpty(string cardNumber) =>
            string.IsNullOrEmpty(cardNumber) ? "" : cardNumber[Math.Max(0, cardNumber.Length - 4)..];

        private PaymentProviderRequest MapToProviderRequest(PostPaymentRequest postPaymentRequest)
        {
            return new PaymentProviderRequest
            {
                CardNumber = postPaymentRequest.CardNumber,
                ExpiryDate = $"{postPaymentRequest.ExpiryMonth.ToString().PadLeft(2, '0')}/{postPaymentRequest.ExpiryYear}",
                Currency = postPaymentRequest.Currency,
                Amount = postPaymentRequest.Amount,
                Cvv = postPaymentRequest.Cvv
            };
        }
    }
}
