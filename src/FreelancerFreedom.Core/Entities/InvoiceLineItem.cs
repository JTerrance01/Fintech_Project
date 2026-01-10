namespace FreelancerFreedom.Core.Entities;

public class InvoiceLineItem : BaseEntity
{
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1;
    public decimal Rate { get; set; } = 0;

    public decimal Total => Quantity * Rate;

    // Invoice relationship
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;

    // Optional link to time entry
    public Guid? TimeEntryId { get; set; }
    public TimeEntry? TimeEntry { get; set; }
}
