using FreelancerFreedom.Core.Enums;

namespace FreelancerFreedom.Core.Entities;

public class RecurringProfile : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }

    public RecurringInterval Interval { get; set; } = RecurringInterval.Monthly;
    public RecurringProfileStatus Status { get; set; } = RecurringProfileStatus.Active;
    public LastRunStatus LastRunStatus { get; set; } = LastRunStatus.None;

    public DateTime StartDate { get; set; }
    public DateTime NextRunDate { get; set; }
    public DateTime? LastRunDate { get; set; }
    public DateTime? EndDate { get; set; }

    public string? LastRunError { get; set; }

    // Client relationship
    public Guid ClientId { get; set; }
    public Client Client { get; set; } = null!;

    // Calculate normalized monthly amount for MRR
    public decimal MonthlyAmount => Interval switch
    {
        RecurringInterval.Weekly => Amount * 4.33m,
        RecurringInterval.Monthly => Amount,
        RecurringInterval.Annually => Amount / 12m,
        _ => Amount
    };
}
