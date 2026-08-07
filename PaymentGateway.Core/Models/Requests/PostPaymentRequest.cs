using System.ComponentModel.DataAnnotations;

namespace PaymentGateway.Api.Models.Requests;

public class PostPaymentRequest
{
    [Required, Length(14, 19), RegularExpression(@"^[0-9]+$")]
    public string CardNumber { get; set; } = "";
    [Required]
    public int ExpiryMonth { get; set; }
    [Required, Length(4, 4)]
    public int ExpiryYear { get; set; }
    [Required, Length(3, 3)]
    public string Currency { get; set; } = "";
    [Required]
    public int Amount { get; set; }
    [Required, Range(100, 999)]
    public int Cvv { get; set; }
}