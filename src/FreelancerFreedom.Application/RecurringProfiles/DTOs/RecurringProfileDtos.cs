using FreelancerFreedom.Core.Enums;

namespace FreelancerFreedom.Application.RecurringProfiles.DTOs;

public record RecurringProfileDto(
    Guid Id,
    string Name,
    string Description,
    decimal Amount,
    RecurringInterval Interval,
    RecurringProfileStatus Status,
    LastRunStatus LastRunStatus,
    DateTime StartDate,
    DateTime NextRunDate,
    DateTime? LastRunDate,
    DateTime? EndDate,
    string? LastRunError,
    Guid ClientId,
    string ClientName,
    decimal MonthlyAmount,
    DateTime CreatedAt);

public record RecurringProfileSummaryDto(
    Guid Id,
    string Name,
    string Description,
    decimal Amount,
    RecurringInterval Interval,
    RecurringProfileStatus Status,
    DateTime StartDate,
    DateTime NextRunDate,
    DateTime? EndDate,
    Guid ClientId,
    string ClientName);

public record CreateRecurringProfileRequest(
    string Name,
    string Description,
    decimal Amount,
    RecurringInterval Interval,
    DateTime StartDate,
    DateTime? EndDate,
    Guid ClientId);

public record UpdateRecurringProfileRequest(
    string Name,
    string Description,
    decimal Amount,
    RecurringInterval Interval,
    DateTime? EndDate,
    Guid ClientId);

public record UpdateRecurringProfileStatusRequest(
    RecurringProfileStatus Status);

public record RecurringProfileListResponse(
    List<RecurringProfileSummaryDto> Profiles,
    int TotalCount,
    int ActiveCount,
    decimal TotalMRR);
