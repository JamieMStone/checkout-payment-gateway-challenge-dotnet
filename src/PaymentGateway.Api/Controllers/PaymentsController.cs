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

    public PaymentsController(IPaymentService paymentService)
    {
        _paymentsService = paymentService;
    }

    [HttpPost]
    public async Task<ActionResult<PostPaymentResponse?>> PostPaymentAsync([FromBody]PostPaymentRequest postPaymentRequest)
    {
        try
        {
            var payment = await _paymentsService.ProcessPaymentAsync(postPaymentRequest);

            return new OkObjectResult(payment);
        }
        catch (ArgumentException ex)
        {
            return new BadRequestObjectResult(ex.Message);
        }
        catch (Exception)
        {
            return Problem("An unexpected error occurred");
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PostPaymentResponse?>> GetPaymentAsync(Guid id)
    {
        var payment = _paymentsService.GetPayment(id);

        if (payment == null)
        {
            return NotFound($"Payment id: {id} not found" );
        }

        return new OkObjectResult(payment);
    }
}