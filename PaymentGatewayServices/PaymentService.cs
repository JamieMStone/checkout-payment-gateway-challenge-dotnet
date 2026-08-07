using PaymentGateway.Api.Models;
using PaymentGateway.Api.Models.Requests;
using PaymentGateway.Api.Models.Responses;

namespace PaymentGateway.Api.Services
{

    public interface IPaymentService
    {
        Task<PostPaymentResponse> ProcessPaymentAsync(PostPaymentRequest postPaymentRequest);
        PostPaymentResponse GetPayment(Guid id);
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

        public PostPaymentResponse GetPayment(Guid id)
        {
            return _PaymentsRepository.Get(id);
        }

        public async Task<PostPaymentResponse> ProcessPaymentAsync(PostPaymentRequest postPaymentRequest)
        {
            var response = await _PaymentProviderClient.ProcessPaymentAsync(MapToProviderRequest(postPaymentRequest));

            var paymentResponse = new PostPaymentResponse
            {
                Id = Guid.NewGuid(),
                Status = response.Authorized ? PaymentStatus.Authorized : PaymentStatus.Declined,
                CardNumberLastFour = int.Parse(postPaymentRequest.CardNumber[^4..]),
                ExpiryMonth = postPaymentRequest.ExpiryMonth,
                ExpiryYear = postPaymentRequest.ExpiryYear,
                Currency = postPaymentRequest.Currency,
                Amount = postPaymentRequest.Amount
            };

            _PaymentsRepository.Add(paymentResponse);

            return paymentResponse;
        }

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
