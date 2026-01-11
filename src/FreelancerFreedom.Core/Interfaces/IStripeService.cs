namespace FreelancerFreedom.Core.Interfaces;

public interface IStripeService
{
    /// <summary>
    /// Create a PaymentIntent for an invoice
    /// </summary>
    Task<PaymentIntentResult> CreatePaymentIntentAsync(Guid invoiceId, decimal amount, string currency = "usd");

    /// <summary>
    /// Get balance transaction details to extract fee information
    /// </summary>
    Task<BalanceTransactionResult?> GetBalanceTransactionAsync(string chargeId);
}

public record PaymentIntentResult(
    string PaymentIntentId,
    string ClientSecret,
    string Status);

public record BalanceTransactionResult(
    decimal GrossAmount,
    decimal Fee,
    decimal NetAmount,
    string Currency);
