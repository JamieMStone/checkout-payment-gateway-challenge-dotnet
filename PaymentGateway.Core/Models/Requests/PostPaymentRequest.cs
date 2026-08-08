using System.ComponentModel.DataAnnotations;

namespace PaymentGateway.Api.Models.Requests;

public class PostPaymentRequest
{
    [Required, Length(14, 19), RegularExpression(@"^[0-9]+$")]
    public string CardNumber { get; set; } = "";
    [Required, Range(1, 12)]
    public int ExpiryMonth { get; set; }
    [Required, Range(1000, 9999)]
    public int ExpiryYear { get; set; }
    [Required, RegularExpression("^(GBP|EUR|USD)$")]
    public string Currency { get; set; } = "";
    [Required, Range(1, int.MaxValue)]
    public int Amount { get; set; }
    [Required, Length(3, 4), RegularExpression(@"^[0-9]+$")]
    public string Cvv { get; set; } = "";
}