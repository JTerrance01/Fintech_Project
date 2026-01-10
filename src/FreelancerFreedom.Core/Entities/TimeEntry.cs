namespace FreelancerFreedom.Core.Entities;

public class TimeEntry : TenantEntity
{
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool IsBilled { get; set; } = false;
    public decimal HourlyRate { get; set; } = 0;

    // Client relationship
    public Guid ClientId { get; set; }
    public Client Client { get; set; } = null!;

    // Calculated properties
    public TimeSpan? Duration => EndTime.HasValue ? EndTime.Value - StartTime : null;
    public decimal? TotalHours => Duration?.TotalHours is double h ? (decimal)h : null;
    public decimal? TotalAmount => TotalHours.HasValue ? TotalHours.Value * HourlyRate : null;
}
