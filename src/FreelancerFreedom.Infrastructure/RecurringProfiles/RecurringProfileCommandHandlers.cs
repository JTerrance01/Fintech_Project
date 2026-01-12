using FreelancerFreedom.Application.RecurringProfiles.Commands;
using FreelancerFreedom.Application.RecurringProfiles.DTOs;
using FreelancerFreedom.Core.Entities;
using FreelancerFreedom.Core.Enums;
using FreelancerFreedom.Core.Exceptions;
using FreelancerFreedom.Core.Interfaces;
using FreelancerFreedom.Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FreelancerFreedom.Infrastructure.RecurringProfiles;

public class GetRecurringProfilesQueryHandler : IRequestHandler<GetRecurringProfilesQuery, RecurringProfileListResponse>
{
    private readonly ApplicationDbContext _context;

    public GetRecurringProfilesQueryHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<RecurringProfileListResponse> Handle(GetRecurringProfilesQuery request, CancellationToken cancellationToken)
    {
        var query = _context.RecurringProfiles
            .Include(r => r.Client)
            .AsQueryable();

        if (request.ActiveOnly == true)
        {
            query = query.Where(r => r.Status == RecurringProfileStatus.Active);
        }

        var profiles = await query
            .OrderBy(r => r.NextRunDate)
            .Select(r => new RecurringProfileSummaryDto(
                r.Id,
                r.Name,
                r.Description,
                r.Amount,
                r.Interval,
                r.Status,
                r.StartDate,
                r.NextRunDate,
                r.EndDate,
                r.ClientId,
                r.Client.Name))
            .ToListAsync(cancellationToken);

        var activeProfiles = profiles.Where(p => p.Status == RecurringProfileStatus.Active).ToList();
        var totalMRR = await _context.RecurringProfiles
            .Where(r => r.Status == RecurringProfileStatus.Active)
            .SumAsync(r => r.Interval == RecurringInterval.Weekly ? r.Amount * 4.33m :
                           r.Interval == RecurringInterval.Annually ? r.Amount / 12m :
                           r.Amount, cancellationToken);

        return new RecurringProfileListResponse(profiles, profiles.Count, activeProfiles.Count, totalMRR);
    }
}

public class GetRecurringProfileByIdQueryHandler : IRequestHandler<GetRecurringProfileByIdQuery, RecurringProfileDto?>
{
    private readonly ApplicationDbContext _context;

    public GetRecurringProfileByIdQueryHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<RecurringProfileDto?> Handle(GetRecurringProfileByIdQuery request, CancellationToken cancellationToken)
    {
        var profile = await _context.RecurringProfiles
            .Include(r => r.Client)
            .Where(r => r.Id == request.Id)
            .Select(r => new RecurringProfileDto(
                r.Id,
                r.Name,
                r.Description,
                r.Amount,
                r.Interval,
                r.Status,
                r.LastRunStatus,
                r.StartDate,
                r.NextRunDate,
                r.LastRunDate,
                r.EndDate,
                r.LastRunError,
                r.ClientId,
                r.Client.Name,
                r.Interval == RecurringInterval.Weekly ? r.Amount * 4.33m :
                r.Interval == RecurringInterval.Annually ? r.Amount / 12m :
                r.Amount,
                r.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);

        return profile;
    }
}

public class CreateRecurringProfileCommandHandler : IRequestHandler<CreateRecurringProfileCommand, RecurringProfileDto>
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;

    public CreateRecurringProfileCommandHandler(ApplicationDbContext context, ICurrentTenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    public async Task<RecurringProfileDto> Handle(CreateRecurringProfileCommand command, CancellationToken cancellationToken)
    {
        var tenantId = _tenantService.TenantId
            ?? throw new UnauthorizedAccessException("Tenant context not established");

        var request = command.Request;

        // Verify client exists and belongs to tenant
        var client = await _context.Clients
            .FirstOrDefaultAsync(c => c.Id == request.ClientId, cancellationToken)
            ?? throw new NotFoundException("Client", request.ClientId);

        // Calculate next run date based on start date
        var nextRunDate = CalculateNextRunDate(request.StartDate, request.Interval);

        var profile = new RecurringProfile
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name,
            Description = request.Description,
            Amount = request.Amount,
            Interval = request.Interval,
            Status = RecurringProfileStatus.Active,
            LastRunStatus = LastRunStatus.None,
            StartDate = request.StartDate,
            NextRunDate = nextRunDate,
            EndDate = request.EndDate,
            ClientId = request.ClientId
        };

        _context.RecurringProfiles.Add(profile);
        await _context.SaveChangesAsync(cancellationToken);

        return new RecurringProfileDto(
            profile.Id,
            profile.Name,
            profile.Description,
            profile.Amount,
            profile.Interval,
            profile.Status,
            profile.LastRunStatus,
            profile.StartDate,
            profile.NextRunDate,
            profile.LastRunDate,
            profile.EndDate,
            profile.LastRunError,
            profile.ClientId,
            client.Name,
            profile.MonthlyAmount,
            profile.CreatedAt);
    }

    private static DateTime CalculateNextRunDate(DateTime startDate, RecurringInterval interval)
    {
        var now = DateTime.UtcNow.Date;

        // If start date is in the future, use it as next run date
        if (startDate.Date >= now)
        {
            return startDate.Date;
        }

        // Otherwise calculate the next occurrence from start date
        var nextDate = startDate.Date;
        while (nextDate < now)
        {
            nextDate = interval switch
            {
                RecurringInterval.Weekly => nextDate.AddDays(7),
                RecurringInterval.Monthly => nextDate.AddMonths(1),
                RecurringInterval.Annually => nextDate.AddYears(1),
                _ => nextDate.AddMonths(1)
            };
        }

        return nextDate;
    }
}

public class UpdateRecurringProfileCommandHandler : IRequestHandler<UpdateRecurringProfileCommand, RecurringProfileDto>
{
    private readonly ApplicationDbContext _context;

    public UpdateRecurringProfileCommandHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<RecurringProfileDto> Handle(UpdateRecurringProfileCommand command, CancellationToken cancellationToken)
    {
        var profile = await _context.RecurringProfiles
            .Include(r => r.Client)
            .FirstOrDefaultAsync(r => r.Id == command.Id, cancellationToken)
            ?? throw new NotFoundException("RecurringProfile", command.Id);

        var request = command.Request;

        // Verify client exists
        var client = await _context.Clients
            .FirstOrDefaultAsync(c => c.Id == request.ClientId, cancellationToken)
            ?? throw new NotFoundException("Client", request.ClientId);

        profile.Name = request.Name;
        profile.Description = request.Description;
        profile.Amount = request.Amount;
        profile.Interval = request.Interval;
        // Note: StartDate is immutable after creation
        profile.EndDate = request.EndDate;
        profile.ClientId = request.ClientId;
        profile.UpdatedAt = DateTime.UtcNow;

        // Recalculate next run date if interval changed (StartDate stays the same)
        profile.NextRunDate = CalculateNextRunDate(profile.StartDate, request.Interval, profile.LastRunDate);

        await _context.SaveChangesAsync(cancellationToken);

        return new RecurringProfileDto(
            profile.Id,
            profile.Name,
            profile.Description,
            profile.Amount,
            profile.Interval,
            profile.Status,
            profile.LastRunStatus,
            profile.StartDate,
            profile.NextRunDate,
            profile.LastRunDate,
            profile.EndDate,
            profile.LastRunError,
            profile.ClientId,
            client.Name,
            profile.MonthlyAmount,
            profile.CreatedAt);
    }

    private static DateTime CalculateNextRunDate(DateTime startDate, RecurringInterval interval, DateTime? lastRunDate)
    {
        var now = DateTime.UtcNow.Date;
        var baseDate = lastRunDate ?? startDate;

        if (baseDate.Date >= now)
        {
            return baseDate.Date;
        }

        var nextDate = baseDate.Date;
        while (nextDate < now)
        {
            nextDate = interval switch
            {
                RecurringInterval.Weekly => nextDate.AddDays(7),
                RecurringInterval.Monthly => nextDate.AddMonths(1),
                RecurringInterval.Annually => nextDate.AddYears(1),
                _ => nextDate.AddMonths(1)
            };
        }

        return nextDate;
    }
}

public class UpdateRecurringProfileStatusCommandHandler : IRequestHandler<UpdateRecurringProfileStatusCommand, RecurringProfileDto>
{
    private readonly ApplicationDbContext _context;

    public UpdateRecurringProfileStatusCommandHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<RecurringProfileDto> Handle(UpdateRecurringProfileStatusCommand command, CancellationToken cancellationToken)
    {
        var profile = await _context.RecurringProfiles
            .Include(r => r.Client)
            .FirstOrDefaultAsync(r => r.Id == command.Id, cancellationToken)
            ?? throw new NotFoundException("RecurringProfile", command.Id);

        profile.Status = command.Request.Status;
        profile.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return new RecurringProfileDto(
            profile.Id,
            profile.Name,
            profile.Description,
            profile.Amount,
            profile.Interval,
            profile.Status,
            profile.LastRunStatus,
            profile.StartDate,
            profile.NextRunDate,
            profile.LastRunDate,
            profile.EndDate,
            profile.LastRunError,
            profile.ClientId,
            profile.Client.Name,
            profile.MonthlyAmount,
            profile.CreatedAt);
    }
}

public class DeleteRecurringProfileCommandHandler : IRequestHandler<DeleteRecurringProfileCommand, bool>
{
    private readonly ApplicationDbContext _context;

    public DeleteRecurringProfileCommandHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DeleteRecurringProfileCommand command, CancellationToken cancellationToken)
    {
        var profile = await _context.RecurringProfiles
            .FirstOrDefaultAsync(r => r.Id == command.Id, cancellationToken)
            ?? throw new NotFoundException("RecurringProfile", command.Id);

        // Soft delete by setting status to Ended instead of removing
        profile.Status = RecurringProfileStatus.Ended;
        profile.EndDate = DateTime.UtcNow;
        profile.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
