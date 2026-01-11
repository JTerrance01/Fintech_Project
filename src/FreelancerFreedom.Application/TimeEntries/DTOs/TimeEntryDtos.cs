namespace FreelancerFreedom.Application.TimeEntries.DTOs;

public record TimeEntryDto(
    Guid Id,
    DateTime StartTime,
    DateTime? EndTime,
    string Description,
    bool IsBilled,
    decimal HourlyRate,
    Guid ClientId,
    string ClientName,
    double? DurationHours,
    decimal? TotalAmount,
    DateTime CreatedAt);

public record TimeEntrySummaryDto(
    Guid Id,
    DateTime StartTime,
    DateTime? EndTime,
    string Description,
    bool IsBilled,
    decimal HourlyRate,
    Guid ClientId,
    string ClientName,
    double? DurationHours,
    decimal? TotalAmount);

public record CreateTimeEntryRequest(
    Guid ClientId,
    DateTime StartTime,
    DateTime? EndTime,
    string Description,
    decimal HourlyRate);

public record UpdateTimeEntryRequest(
    Guid ClientId,
    DateTime StartTime,
    DateTime? EndTime,
    string Description,
    decimal HourlyRate);

public record StartTimerRequest(
    Guid ClientId,
    decimal HourlyRate);

public record StopTimerRequest(
    string Description);

public record TimeEntryListResponse(
    List<TimeEntrySummaryDto> TimeEntries,
    int TotalCount,
    decimal TotalUnbilledHours,
    decimal TotalUnbilledAmount);

public record ConvertToInvoiceRequest(
    List<Guid> TimeEntryIds,
    DateTime IssueDate,
    DateTime? DueDate,
    string? Notes,
    decimal TaxRate);
