using Microsoft.AspNetCore.Mvc;
using PaymentGateway.Api.Models.Requests;
using PaymentGateway.Api.Models.Responses;
using PaymentGateway.Api.Services;

namespace PaymentGateway.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class PaymentsController : Controller
{
    private readonly IPaymentService _paymentsService;
    private readonly ILogger<PaymentsController> _logger;
    private const string InvalidPaymentRequest = "Rejecting invalid POST payment request: {Errors}";

    public PaymentsController(IPaymentService paymentService, ILogger<PaymentsController> logger)
    {
        _paymentsService = paymentService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<ActionResult<PostPaymentResponse?>> PostPaymentAsync([FromBody]PostPaymentRequest postPaymentRequest)
    {
        if (!ModelState.IsValid)
        {
            _logger.LogInformation(InvalidPaymentRequest, ModelState);
            return new BadRequestObjectResult(_paymentsService.RejectPayment(postPaymentRequest));
        }

        try
        {
            var payment = await _paymentsService.ProcessPaymentAsync(postPaymentRequest);

            return new OkObjectResult(payment);
        }
        catch (ArgumentException ex)
        {
            _logger.LogInformation(ex, InvalidPaymentRequest, ModelState);
            return new BadRequestObjectResult(_paymentsService.RejectPayment(postPaymentRequest));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while processing payment");
            return Problem("An unexpected error occurred");
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PostPaymentResponse?>> GetPaymentAsync(Guid id)
    {
        try
        {
            var payment = _paymentsService.GetPayment(id);

            if (payment == null)
            {
                return NotFound($"Payment id: {id} not found" );
            }

            return new OkObjectResult(payment);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while retrieving payment {PaymentId}", id);
            return Problem("An unexpected error occurred");
        }
    }
}