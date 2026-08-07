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

            var response = await _PaymentProviderClient.ProcessPaymentAsync(postPaymentRequest);

            return new PostPaymentResponse();
        }
    }
}
