using FreelancerFreedom.Application.Invoices.DTOs;
using FreelancerFreedom.Application.TimeEntries.Commands;
using FreelancerFreedom.Application.TimeEntries.DTOs;
using FreelancerFreedom.Core.Entities;
using FreelancerFreedom.Core.Enums;
using FreelancerFreedom.Core.Exceptions;
using FreelancerFreedom.Core.Interfaces;
using FreelancerFreedom.Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FreelancerFreedom.Infrastructure.TimeEntries;

public class GetTimeEntriesQueryHandler : IRequestHandler<GetTimeEntriesQuery, TimeEntryListResponse>
{
    private readonly ApplicationDbContext _context;

    public GetTimeEntriesQueryHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TimeEntryListResponse> Handle(GetTimeEntriesQuery request, CancellationToken cancellationToken)
    {
        var query = _context.TimeEntries
            .Include(t => t.Client)
            .AsQueryable();

        // Apply filters
        if (request.IsBilled.HasValue)
        {
            query = query.Where(t => t.IsBilled == request.IsBilled.Value);
        }

        if (request.ClientId.HasValue)
        {
            query = query.Where(t => t.ClientId == request.ClientId.Value);
        }

        var timeEntries = await query
            .OrderByDescending(t => t.StartTime)
            .Select(t => new TimeEntrySummaryDto(
                t.Id,
                t.StartTime,
                t.EndTime,
                t.Description,
                t.IsBilled,
                t.HourlyRate,
                t.ClientId,
                t.Client.Name,
                t.EndTime.HasValue ? (t.EndTime.Value - t.StartTime).TotalHours : null,
                t.EndTime.HasValue ? (decimal)(t.EndTime.Value - t.StartTime).TotalHours * t.HourlyRate : null,
                t.EndTime.HasValue && string.IsNullOrWhiteSpace(t.Description) && !t.IsBilled))
            .ToListAsync(cancellationToken);

        // Calculate totals for unbilled entries
        var unbilledEntries = timeEntries.Where(t => !t.IsBilled && t.DurationHours.HasValue).ToList();
        var totalUnbilledHours = (decimal)unbilledEntries.Sum(t => t.DurationHours ?? 0);
        var totalUnbilledAmount = unbilledEntries.Sum(t => t.TotalAmount ?? 0);

        return new TimeEntryListResponse(timeEntries, timeEntries.Count, totalUnbilledHours, totalUnbilledAmount);
    }
}

public class GetTimeEntryByIdQueryHandler : IRequestHandler<GetTimeEntryByIdQuery, TimeEntryDto?>
{
    private readonly ApplicationDbContext _context;

    public GetTimeEntryByIdQueryHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TimeEntryDto?> Handle(GetTimeEntryByIdQuery request, CancellationToken cancellationToken)
    {
        var timeEntry = await _context.TimeEntries
            .Include(t => t.Client)
            .Where(t => t.Id == request.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (timeEntry == null)
        {
            return null;
        }

        return MapToDto(timeEntry);
    }

    private static TimeEntryDto MapToDto(TimeEntry timeEntry)
    {
        var needsDescription = timeEntry.EndTime.HasValue
            && string.IsNullOrWhiteSpace(timeEntry.Description)
            && !timeEntry.IsBilled;

        return new TimeEntryDto(
            timeEntry.Id,
            timeEntry.StartTime,
            timeEntry.EndTime,
            timeEntry.Description,
            timeEntry.IsBilled,
            timeEntry.HourlyRate,
            timeEntry.ClientId,
            timeEntry.Client.Name,
            timeEntry.TotalHours.HasValue ? (double)timeEntry.TotalHours.Value : null,
            timeEntry.TotalAmount,
            timeEntry.CreatedAt,
            needsDescription);
    }
}

public class GetActiveTimerQueryHandler : IRequestHandler<GetActiveTimerQuery, TimeEntryDto?>
{
    private readonly ApplicationDbContext _context;

    public GetActiveTimerQueryHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TimeEntryDto?> Handle(GetActiveTimerQuery request, CancellationToken cancellationToken)
    {
        // An active timer is a time entry with no end time
        var timeEntry = await _context.TimeEntries
            .Include(t => t.Client)
            .Where(t => t.EndTime == null)
            .OrderByDescending(t => t.StartTime)
            .FirstOrDefaultAsync(cancellationToken);

        if (timeEntry == null)
        {
            return null;
        }

        return new TimeEntryDto(
            timeEntry.Id,
            timeEntry.StartTime,
            timeEntry.EndTime,
            timeEntry.Description,
            timeEntry.IsBilled,
            timeEntry.HourlyRate,
            timeEntry.ClientId,
            timeEntry.Client.Name,
            null, // Duration calculated on frontend for running timer
            null, // Amount calculated on frontend for running timer
            timeEntry.CreatedAt);
    }
}

public class CreateTimeEntryCommandHandler : IRequestHandler<CreateTimeEntryCommand, TimeEntryDto>
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;

    public CreateTimeEntryCommandHandler(ApplicationDbContext context, ICurrentTenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    public async Task<TimeEntryDto> Handle(CreateTimeEntryCommand command, CancellationToken cancellationToken)
    {
        var tenantId = _tenantService.TenantId
            ?? throw new UnauthorizedAccessException("Tenant context not established");

        var request = command.Request;

        // Verify client exists and belongs to tenant
        var client = await _context.Clients
            .FirstOrDefaultAsync(c => c.Id == request.ClientId, cancellationToken)
            ?? throw new NotFoundException("Client", request.ClientId);

        var timeEntry = new TimeEntry
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ClientId = request.ClientId,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            Description = request.Description,
            HourlyRate = request.HourlyRate,
            IsBilled = false
        };

        _context.TimeEntries.Add(timeEntry);
        await _context.SaveChangesAsync(cancellationToken);

        // Load client for response
        timeEntry.Client = client;

        return MapToDto(timeEntry);
    }

    private static TimeEntryDto MapToDto(TimeEntry timeEntry)
    {
        return new TimeEntryDto(
            timeEntry.Id,
            timeEntry.StartTime,
            timeEntry.EndTime,
            timeEntry.Description,
            timeEntry.IsBilled,
            timeEntry.HourlyRate,
            timeEntry.ClientId,
            timeEntry.Client.Name,
            timeEntry.TotalHours.HasValue ? (double)timeEntry.TotalHours.Value : null,
            timeEntry.TotalAmount,
            timeEntry.CreatedAt);
    }
}

public class UpdateTimeEntryCommandHandler : IRequestHandler<UpdateTimeEntryCommand, TimeEntryDto>
{
    private readonly ApplicationDbContext _context;

    public UpdateTimeEntryCommandHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TimeEntryDto> Handle(UpdateTimeEntryCommand command, CancellationToken cancellationToken)
    {
        var timeEntry = await _context.TimeEntries
            .Include(t => t.Client)
            .FirstOrDefaultAsync(t => t.Id == command.Id, cancellationToken)
            ?? throw new NotFoundException("TimeEntry", command.Id);

        // Cannot edit billed time entries
        if (timeEntry.IsBilled)
        {
            throw new DomainException("Cannot edit a time entry that has been billed");
        }

        var request = command.Request;

        // Verify client exists
        var client = await _context.Clients
            .FirstOrDefaultAsync(c => c.Id == request.ClientId, cancellationToken)
            ?? throw new NotFoundException("Client", request.ClientId);

        timeEntry.ClientId = request.ClientId;
        timeEntry.Client = client;
        timeEntry.StartTime = request.StartTime;
        timeEntry.EndTime = request.EndTime;
        timeEntry.Description = request.Description;
        timeEntry.HourlyRate = request.HourlyRate;
        timeEntry.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(timeEntry);
    }

    private static TimeEntryDto MapToDto(TimeEntry timeEntry)
    {
        return new TimeEntryDto(
            timeEntry.Id,
            timeEntry.StartTime,
            timeEntry.EndTime,
            timeEntry.Description,
            timeEntry.IsBilled,
            timeEntry.HourlyRate,
            timeEntry.ClientId,
            timeEntry.Client.Name,
            timeEntry.TotalHours.HasValue ? (double)timeEntry.TotalHours.Value : null,
            timeEntry.TotalAmount,
            timeEntry.CreatedAt);
    }
}

public class DeleteTimeEntryCommandHandler : IRequestHandler<DeleteTimeEntryCommand, bool>
{
    private readonly ApplicationDbContext _context;

    public DeleteTimeEntryCommandHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DeleteTimeEntryCommand command, CancellationToken cancellationToken)
    {
        var timeEntry = await _context.TimeEntries
            .FirstOrDefaultAsync(t => t.Id == command.Id, cancellationToken)
            ?? throw new NotFoundException("TimeEntry", command.Id);

        // Cannot delete billed time entries
        if (timeEntry.IsBilled)
        {
            throw new DomainException("Cannot delete a time entry that has been billed");
        }

        _context.TimeEntries.Remove(timeEntry);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}

public class StartTimerCommandHandler : IRequestHandler<StartTimerCommand, StartTimerResponse>
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;

    public StartTimerCommandHandler(ApplicationDbContext context, ICurrentTenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    public async Task<StartTimerResponse> Handle(StartTimerCommand command, CancellationToken cancellationToken)
    {
        var tenantId = _tenantService.TenantId
            ?? throw new UnauthorizedAccessException("Tenant context not established");

        var request = command.Request;

        // Verify client exists
        var client = await _context.Clients
            .FirstOrDefaultAsync(c => c.Id == request.ClientId, cancellationToken)
            ?? throw new NotFoundException("Client", request.ClientId);

        // Stop any existing active timer (auto-stop behavior)
        var activeTimer = await _context.TimeEntries
            .Include(t => t.Client)
            .Where(t => t.EndTime == null)
            .FirstOrDefaultAsync(cancellationToken);

        TimeEntryDto? autoStoppedTimerDto = null;

        if (activeTimer != null)
        {
            activeTimer.EndTime = DateTime.UtcNow;
            activeTimer.UpdatedAt = DateTime.UtcNow;

            // Mark as needing description if empty
            var needsDescription = string.IsNullOrWhiteSpace(activeTimer.Description);

            autoStoppedTimerDto = new TimeEntryDto(
                activeTimer.Id,
                activeTimer.StartTime,
                activeTimer.EndTime,
                activeTimer.Description,
                activeTimer.IsBilled,
                activeTimer.HourlyRate,
                activeTimer.ClientId,
                activeTimer.Client.Name,
                activeTimer.TotalHours.HasValue ? (double)activeTimer.TotalHours.Value : null,
                activeTimer.TotalAmount,
                activeTimer.CreatedAt,
                needsDescription);
        }

        // Create new timer
        var timeEntry = new TimeEntry
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ClientId = request.ClientId,
            StartTime = DateTime.UtcNow,
            EndTime = null,
            Description = string.Empty,
            HourlyRate = request.HourlyRate,
            IsBilled = false
        };

        _context.TimeEntries.Add(timeEntry);
        await _context.SaveChangesAsync(cancellationToken);

        timeEntry.Client = client;

        var newTimerDto = new TimeEntryDto(
            timeEntry.Id,
            timeEntry.StartTime,
            timeEntry.EndTime,
            timeEntry.Description,
            timeEntry.IsBilled,
            timeEntry.HourlyRate,
            timeEntry.ClientId,
            timeEntry.Client.Name,
            null,
            null,
            timeEntry.CreatedAt);

        return new StartTimerResponse(newTimerDto, autoStoppedTimerDto);
    }
}

public class StopTimerCommandHandler : IRequestHandler<StopTimerCommand, TimeEntryDto>
{
    private readonly ApplicationDbContext _context;

    public StopTimerCommandHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TimeEntryDto> Handle(StopTimerCommand command, CancellationToken cancellationToken)
    {
        var timeEntry = await _context.TimeEntries
            .Include(t => t.Client)
            .FirstOrDefaultAsync(t => t.Id == command.Id, cancellationToken)
            ?? throw new NotFoundException("TimeEntry", command.Id);

        // Check if timer is already stopped
        if (timeEntry.EndTime.HasValue)
        {
            throw new DomainException("Timer is already stopped");
        }

        var request = command.Request;

        timeEntry.EndTime = DateTime.UtcNow;
        timeEntry.Description = request.Description;
        timeEntry.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return new TimeEntryDto(
            timeEntry.Id,
            timeEntry.StartTime,
            timeEntry.EndTime,
            timeEntry.Description,
            timeEntry.IsBilled,
            timeEntry.HourlyRate,
            timeEntry.ClientId,
            timeEntry.Client.Name,
            timeEntry.TotalHours.HasValue ? (double)timeEntry.TotalHours.Value : null,
            timeEntry.TotalAmount,
            timeEntry.CreatedAt);
    }
}

public class ConvertTimeEntriesToInvoiceCommandHandler : IRequestHandler<ConvertTimeEntriesToInvoiceCommand, InvoiceDto>
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;

    public ConvertTimeEntriesToInvoiceCommandHandler(ApplicationDbContext context, ICurrentTenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    public async Task<InvoiceDto> Handle(ConvertTimeEntriesToInvoiceCommand command, CancellationToken cancellationToken)
    {
        var tenantId = _tenantService.TenantId
            ?? throw new UnauthorizedAccessException("Tenant context not established");

        var request = command.Request;

        // Get all time entries
        var timeEntries = await _context.TimeEntries
            .Include(t => t.Client)
            .Where(t => request.TimeEntryIds.Contains(t.Id))
            .ToListAsync(cancellationToken);

        // Validate all entries were found
        if (timeEntries.Count != request.TimeEntryIds.Count)
        {
            var foundIds = timeEntries.Select(t => t.Id).ToHashSet();
            var missingIds = request.TimeEntryIds.Where(id => !foundIds.Contains(id)).ToList();
            throw new NotFoundException("TimeEntry", missingIds.First());
        }

        // Validate all entries are unbilled
        var billedEntries = timeEntries.Where(t => t.IsBilled).ToList();
        if (billedEntries.Any())
        {
            throw new DomainException($"Cannot convert already billed time entries: {string.Join(", ", billedEntries.Select(t => t.Id))}");
        }

        // Validate all entries are completed (have end time)
        var incompleteEntries = timeEntries.Where(t => !t.EndTime.HasValue).ToList();
        if (incompleteEntries.Any())
        {
            throw new DomainException("Cannot convert time entries with running timers. Please stop all timers first.");
        }

        // Validate all entries have descriptions
        var entriesWithoutDescription = timeEntries.Where(t => string.IsNullOrWhiteSpace(t.Description)).ToList();
        if (entriesWithoutDescription.Any())
        {
            throw new DomainException("All time entries must have descriptions before converting to invoice. Please add descriptions to all entries.");
        }

        // Validate all entries belong to the same client
        var clientIds = timeEntries.Select(t => t.ClientId).Distinct().ToList();
        if (clientIds.Count > 1)
        {
            throw new DomainException("All time entries must belong to the same client");
        }

        var clientId = clientIds.First();
        var client = timeEntries.First().Client;

        // Retry loop to handle concurrent invoice creation (unique constraint on TenantId+InvoiceNumber)
        const int maxRetries = 3;
        for (int attempt = 0; attempt < maxRetries; attempt++)
        {
            try
            {
                // Generate invoice number inside retry loop
                var invoiceNumber = await GenerateInvoiceNumber(tenantId, cancellationToken);

                // Create invoice
                var invoice = new Invoice
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    InvoiceNumber = invoiceNumber,
                    Status = InvoiceStatus.Draft,
                    ClientId = clientId,
                    IssueDate = request.IssueDate,
                    DueDate = request.DueDate,
                    Notes = request.Notes,
                    TaxRate = request.TaxRate
                };

                // Create line items from time entries
                foreach (var timeEntry in timeEntries)
                {
                    var hours = timeEntry.TotalHours ?? 0;
                    invoice.LineItems.Add(new InvoiceLineItem
                    {
                        Id = Guid.NewGuid(),
                        InvoiceId = invoice.Id,
                        Description = $"{timeEntry.Description} ({timeEntry.StartTime:MMM dd} - {Math.Round((double)hours, 2)} hrs)",
                        Quantity = Math.Round(hours, 2),
                        Rate = timeEntry.HourlyRate
                    });

                    // Mark time entry as billed
                    timeEntry.IsBilled = true;
                    timeEntry.UpdatedAt = DateTime.UtcNow;
                }

                _context.Invoices.Add(invoice);
                await _context.SaveChangesAsync(cancellationToken);

                // Load client for response
                invoice.Client = client;

                return MapToInvoiceDto(invoice);
            }
            catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex) && attempt < maxRetries - 1)
            {
                // Clear the change tracker to remove the failed entity
                _context.ChangeTracker.Clear();

                // Re-fetch time entries since change tracker was cleared
                timeEntries = await _context.TimeEntries
                    .Include(t => t.Client)
                    .Where(t => request.TimeEntryIds.Contains(t.Id))
                    .ToListAsync(cancellationToken);

                // Retry with a new invoice number
                continue;
            }
        }

        throw new DomainException("Failed to generate unique invoice number. Please try again.");
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        var message = ex.InnerException?.Message ?? ex.Message;
        return message.Contains("unique", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("duplicate", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("23505"); // PostgreSQL unique violation code
    }

    private async Task<string> GenerateInvoiceNumber(Guid tenantId, CancellationToken cancellationToken)
    {
        var year = DateTime.UtcNow.Year;

        var maxNumber = await _context.Invoices
            .IgnoreQueryFilters()
            .Where(i => i.TenantId == tenantId && i.InvoiceNumber.StartsWith($"INV-{year}-"))
            .Select(i => i.InvoiceNumber)
            .OrderByDescending(n => n)
            .FirstOrDefaultAsync(cancellationToken);

        int nextNumber = 1;
        if (maxNumber != null)
        {
            var parts = maxNumber.Split('-');
            if (parts.Length == 3 && int.TryParse(parts[2], out var currentNumber))
            {
                nextNumber = currentNumber + 1;
            }
        }

        return $"INV-{year}-{nextNumber:D3}";
    }

    private static InvoiceDto MapToInvoiceDto(Invoice invoice)
    {
        var lineItems = invoice.LineItems
            .Select(li => new InvoiceLineItemDto(li.Id, li.Description, li.Quantity, li.Rate, li.Total))
            .ToList();

        return new InvoiceDto(
            invoice.Id,
            invoice.PublicGuid,
            invoice.InvoiceNumber,
            invoice.Status,
            invoice.IssueDate,
            invoice.DueDate,
            invoice.PaidDate,
            invoice.Notes,
            invoice.TaxRate,
            invoice.Subtotal,
            invoice.TaxAmount,
            invoice.Total,
            invoice.ClientId,
            invoice.Client.Name,
            invoice.CreatedAt,
            lineItems);
    }
}
