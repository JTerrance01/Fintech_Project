using FreelancerFreedom.Application.Invoices.Commands;
using FreelancerFreedom.Application.Invoices.DTOs;
using FreelancerFreedom.Core.Entities;
using FreelancerFreedom.Core.Enums;
using FreelancerFreedom.Core.Exceptions;
using FreelancerFreedom.Core.Interfaces;
using FreelancerFreedom.Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FreelancerFreedom.Infrastructure.Invoices;

public class GetInvoicesQueryHandler : IRequestHandler<GetInvoicesQuery, InvoiceListResponse>
{
    private readonly ApplicationDbContext _context;

    public GetInvoicesQueryHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<InvoiceListResponse> Handle(GetInvoicesQuery request, CancellationToken cancellationToken)
    {
        var invoices = await _context.Invoices
            .Include(i => i.Client)
            .Include(i => i.LineItems)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new InvoiceSummaryDto(
                i.Id,
                i.InvoiceNumber,
                i.Status,
                i.IssueDate,
                i.DueDate,
                i.LineItems.Sum(li => li.Quantity * li.Rate) * (1 + i.TaxRate),
                i.ClientId,
                i.Client.Name))
            .ToListAsync(cancellationToken);

        return new InvoiceListResponse(invoices, invoices.Count);
    }
}

public class GetInvoiceByIdQueryHandler : IRequestHandler<GetInvoiceByIdQuery, InvoiceDto?>
{
    private readonly ApplicationDbContext _context;

    public GetInvoiceByIdQueryHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<InvoiceDto?> Handle(GetInvoiceByIdQuery request, CancellationToken cancellationToken)
    {
        var invoice = await _context.Invoices
            .Include(i => i.Client)
            .Include(i => i.LineItems)
            .Where(i => i.Id == request.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (invoice == null)
        {
            return null;
        }

        return MapToDto(invoice);
    }

    private static InvoiceDto MapToDto(Invoice invoice)
    {
        var lineItems = invoice.LineItems
            .Select(li => new InvoiceLineItemDto(li.Id, li.Description, li.Quantity, li.Rate, li.Total))
            .ToList();

        return new InvoiceDto(
            invoice.Id,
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

public class CreateInvoiceCommandHandler : IRequestHandler<CreateInvoiceCommand, InvoiceDto>
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;

    public CreateInvoiceCommandHandler(ApplicationDbContext context, ICurrentTenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    public async Task<InvoiceDto> Handle(CreateInvoiceCommand command, CancellationToken cancellationToken)
    {
        var tenantId = _tenantService.TenantId
            ?? throw new UnauthorizedAccessException("Tenant context not established");

        var request = command.Request;

        // Verify client exists and belongs to tenant
        var client = await _context.Clients
            .FirstOrDefaultAsync(c => c.Id == request.ClientId, cancellationToken)
            ?? throw new NotFoundException("Client", request.ClientId);

        // Generate invoice number
        var invoiceNumber = await GenerateInvoiceNumber(tenantId, cancellationToken);

        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            InvoiceNumber = invoiceNumber,
            Status = InvoiceStatus.Draft,
            ClientId = request.ClientId,
            IssueDate = request.IssueDate,
            DueDate = request.DueDate,
            Notes = request.Notes,
            TaxRate = request.TaxRate
        };

        foreach (var lineItem in request.LineItems)
        {
            invoice.LineItems.Add(new InvoiceLineItem
            {
                Id = Guid.NewGuid(),
                InvoiceId = invoice.Id,
                Description = lineItem.Description,
                Quantity = lineItem.Quantity,
                Rate = lineItem.Rate
            });
        }

        _context.Invoices.Add(invoice);
        await _context.SaveChangesAsync(cancellationToken);

        // Reload with client info
        await _context.Entry(invoice).Reference(i => i.Client).LoadAsync(cancellationToken);

        return MapToDto(invoice);
    }

    private async Task<string> GenerateInvoiceNumber(Guid tenantId, CancellationToken cancellationToken)
    {
        var year = DateTime.UtcNow.Year;
        var count = await _context.Invoices
            .IgnoreQueryFilters()
            .Where(i => i.TenantId == tenantId && i.CreatedAt.Year == year)
            .CountAsync(cancellationToken);

        return $"INV-{year}-{(count + 1):D3}";
    }

    private static InvoiceDto MapToDto(Invoice invoice)
    {
        var lineItems = invoice.LineItems
            .Select(li => new InvoiceLineItemDto(li.Id, li.Description, li.Quantity, li.Rate, li.Total))
            .ToList();

        return new InvoiceDto(
            invoice.Id,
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

public class UpdateInvoiceCommandHandler : IRequestHandler<UpdateInvoiceCommand, InvoiceDto>
{
    private readonly ApplicationDbContext _context;

    public UpdateInvoiceCommandHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<InvoiceDto> Handle(UpdateInvoiceCommand command, CancellationToken cancellationToken)
    {
        var invoice = await _context.Invoices
            .Include(i => i.Client)
            .Include(i => i.LineItems)
            .FirstOrDefaultAsync(i => i.Id == command.Id, cancellationToken)
            ?? throw new NotFoundException("Invoice", command.Id);

        // Only allow editing Draft invoices
        if (invoice.Status != InvoiceStatus.Draft)
        {
            throw new DomainException("Only draft invoices can be edited");
        }

        var request = command.Request;

        // Verify client exists
        var client = await _context.Clients
            .FirstOrDefaultAsync(c => c.Id == request.ClientId, cancellationToken)
            ?? throw new NotFoundException("Client", request.ClientId);

        invoice.ClientId = request.ClientId;
        invoice.Client = client;
        invoice.IssueDate = request.IssueDate;
        invoice.DueDate = request.DueDate;
        invoice.Notes = request.Notes;
        invoice.TaxRate = request.TaxRate;

        // Handle line items
        var existingLineItemIds = invoice.LineItems.Select(li => li.Id).ToHashSet();
        var updatedLineItemIds = request.LineItems
            .Where(li => li.Id.HasValue)
            .Select(li => li.Id!.Value)
            .ToHashSet();

        // Remove deleted line items
        var lineItemsToRemove = invoice.LineItems
            .Where(li => !updatedLineItemIds.Contains(li.Id))
            .ToList();

        foreach (var lineItem in lineItemsToRemove)
        {
            invoice.LineItems.Remove(lineItem);
            _context.InvoiceLineItems.Remove(lineItem);
        }

        // Update existing and add new line items
        foreach (var lineItemRequest in request.LineItems)
        {
            if (lineItemRequest.Id.HasValue && existingLineItemIds.Contains(lineItemRequest.Id.Value))
            {
                // Update existing
                var existingLineItem = invoice.LineItems.First(li => li.Id == lineItemRequest.Id.Value);
                existingLineItem.Description = lineItemRequest.Description;
                existingLineItem.Quantity = lineItemRequest.Quantity;
                existingLineItem.Rate = lineItemRequest.Rate;
            }
            else
            {
                // Add new
                invoice.LineItems.Add(new InvoiceLineItem
                {
                    Id = Guid.NewGuid(),
                    InvoiceId = invoice.Id,
                    Description = lineItemRequest.Description,
                    Quantity = lineItemRequest.Quantity,
                    Rate = lineItemRequest.Rate
                });
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        return MapToDto(invoice);
    }

    private static InvoiceDto MapToDto(Invoice invoice)
    {
        var lineItems = invoice.LineItems
            .Select(li => new InvoiceLineItemDto(li.Id, li.Description, li.Quantity, li.Rate, li.Total))
            .ToList();

        return new InvoiceDto(
            invoice.Id,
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

public class DeleteInvoiceCommandHandler : IRequestHandler<DeleteInvoiceCommand, bool>
{
    private readonly ApplicationDbContext _context;

    public DeleteInvoiceCommandHandler(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DeleteInvoiceCommand command, CancellationToken cancellationToken)
    {
        var invoice = await _context.Invoices
            .Include(i => i.LineItems)
            .Include(i => i.Payment)
            .FirstOrDefaultAsync(i => i.Id == command.Id, cancellationToken)
            ?? throw new NotFoundException("Invoice", command.Id);

        // Only allow deleting Draft invoices
        if (invoice.Status != InvoiceStatus.Draft)
        {
            throw new DomainException("Only draft invoices can be deleted");
        }

        // Remove line items first
        _context.InvoiceLineItems.RemoveRange(invoice.LineItems);
        _context.Invoices.Remove(invoice);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
