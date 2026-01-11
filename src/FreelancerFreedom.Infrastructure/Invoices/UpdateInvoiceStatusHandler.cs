using FreelancerFreedom.Application.Invoices.Commands;
using FreelancerFreedom.Application.Invoices.DTOs;
using FreelancerFreedom.Core.Entities;
using FreelancerFreedom.Core.Enums;
using FreelancerFreedom.Core.Exceptions;
using FreelancerFreedom.Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FreelancerFreedom.Infrastructure.Invoices;

public class UpdateInvoiceStatusHandler : IRequestHandler<UpdateInvoiceStatusCommand, InvoiceDto>
{
    private readonly ApplicationDbContext _context;

    public UpdateInvoiceStatusHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<InvoiceDto> Handle(UpdateInvoiceStatusCommand command, CancellationToken cancellationToken)
    {
        var invoice = await _context.Invoices
            .Include(i => i.Client)
            .Include(i => i.LineItems)
            .FirstOrDefaultAsync(i => i.Id == command.Id, cancellationToken)
            ?? throw new NotFoundException("Invoice", command.Id);

        var newStatus = command.Request.Status;
        var currentStatus = invoice.Status;

        // Validate status transitions
        ValidateStatusTransition(invoice, currentStatus, newStatus);

        // Update status
        invoice.Status = newStatus;

        // Set paid date if transitioning to Paid
        if (newStatus == InvoiceStatus.Paid && currentStatus != InvoiceStatus.Paid)
        {
            invoice.PaidDate = DateTime.UtcNow;
        }
        else if (newStatus != InvoiceStatus.Paid)
        {
            invoice.PaidDate = null;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(invoice);
    }

    private static void ValidateStatusTransition(Invoice invoice, InvoiceStatus currentStatus, InvoiceStatus newStatus)
    {
        // Define valid transitions
        var validTransitions = new Dictionary<InvoiceStatus, HashSet<InvoiceStatus>>
        {
            [InvoiceStatus.Draft] = [InvoiceStatus.Sent, InvoiceStatus.Cancelled],
            [InvoiceStatus.Sent] = [InvoiceStatus.Paid, InvoiceStatus.Failed, InvoiceStatus.Cancelled],
            [InvoiceStatus.Paid] = [], // No transitions from Paid
            [InvoiceStatus.Failed] = [InvoiceStatus.Sent, InvoiceStatus.Cancelled],
            [InvoiceStatus.Cancelled] = [], // No transitions from Cancelled
        };

        if (currentStatus == newStatus)
        {
            return; // No change, no validation needed
        }

        if (!validTransitions.TryGetValue(currentStatus, out var allowedStatuses) ||
            !allowedStatuses.Contains(newStatus))
        {
            throw new DomainException($"Cannot transition invoice from {currentStatus} to {newStatus}");
        }
    }

    private static InvoiceDto MapToDto(Invoice invoice)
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
