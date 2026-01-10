namespace FreelancerFreedom.Core.Entities;

public class Payment : BaseEntity
{
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;

    public string? StripePaymentIntentId { get; set; }
    public string? StripeChargeId { get; set; }

    public decimal GrossAmount { get; set; }
    public decimal StripeFee { get; set; }
    public decimal NetAmount => GrossAmount - StripeFee;

    public DateTime PaidAt { get; set; } = DateTime.UtcNow;
    public string? ReceiptUrl { get; set; }
}
