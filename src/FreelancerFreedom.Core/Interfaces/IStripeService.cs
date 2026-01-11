namespace FreelancerFreedom.Core.Interfaces;

public interface IStripeService
{
    /// <summary>
    /// Create a PaymentIntent for an invoice
    /// </summary>
    Task<PaymentIntentResult> CreatePaymentIntentAsync(Guid invoiceId, decimal amount, string currency = "usd");

    /// <summary>
    /// Get charge details including balance transaction and receipt URL
    /// </summary>
    Task<ChargeDetailsResult?> GetChargeDetailsAsync(string chargeId);
}

public record PaymentIntentResult(
    string PaymentIntentId,
    string ClientSecret,
    string Status);

public record ChargeDetailsResult(
    decimal GrossAmount,
    decimal Fee,
    decimal NetAmount,
    string Currency,
    string? ReceiptUrl);
