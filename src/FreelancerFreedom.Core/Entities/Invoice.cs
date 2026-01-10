using FreelancerFreedom.Core.Enums;

namespace FreelancerFreedom.Core.Entities;

public class Invoice : TenantEntity
{
    public string InvoiceNumber { get; set; } = string.Empty;
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public Guid PublicGuid { get; set; } = Guid.NewGuid();

    public DateTime IssueDate { get; set; } = DateTime.UtcNow;
    public DateTime? DueDate { get; set; }
    public DateTime? PaidDate { get; set; }

    public string? Notes { get; set; }

    // Client relationship
    public Guid ClientId { get; set; }
    public Client Client { get; set; } = null!;

    // Line items
    public ICollection<InvoiceLineItem> LineItems { get; set; } = new List<InvoiceLineItem>();

    // Payment tracking
    public Payment? Payment { get; set; }

    // Calculated properties
    public decimal Subtotal => LineItems.Sum(x => x.Total);
    public decimal TaxRate { get; set; } = 0;
    public decimal TaxAmount => Subtotal * TaxRate;
    public decimal Total => Subtotal + TaxAmount;
}
