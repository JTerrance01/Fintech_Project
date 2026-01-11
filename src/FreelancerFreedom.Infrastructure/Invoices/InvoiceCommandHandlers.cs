using System.Web;
using FreelancerFreedom.Application.Common;
using FreelancerFreedom.Application.Invoices.Commands;
using FreelancerFreedom.Application.Invoices.DTOs;
using FreelancerFreedom.Core.Entities;
using FreelancerFreedom.Core.Enums;
using FreelancerFreedom.Core.Exceptions;
using FreelancerFreedom.Core.Interfaces;
using FreelancerFreedom.Infrastructure.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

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

        // Retry loop to handle concurrent invoice creation (unique constraint on TenantId+InvoiceNumber)
        const int maxRetries = 3;
        for (int attempt = 0; attempt < maxRetries; attempt++)
        {
            try
            {
                // Generate invoice number inside retry loop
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
            catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex) && attempt < maxRetries - 1)
            {
                // Clear the change tracker to remove the failed entity
                _context.ChangeTracker.Clear();
                // Retry with a new invoice number
                continue;
            }
        }

        throw new DomainException("Failed to generate unique invoice number. Please try again.");
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        // Check for unique constraint violation in the exception
        var message = ex.InnerException?.Message ?? ex.Message;
        return message.Contains("unique", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("duplicate", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("23505"); // PostgreSQL unique violation code
    }

    private async Task<string> GenerateInvoiceNumber(Guid tenantId, CancellationToken cancellationToken)
    {
        var year = DateTime.UtcNow.Year;

        // Get the highest existing invoice number for this tenant and year
        var maxNumber = await _context.Invoices
            .IgnoreQueryFilters()
            .Where(i => i.TenantId == tenantId && i.InvoiceNumber.StartsWith($"INV-{year}-"))
            .Select(i => i.InvoiceNumber)
            .OrderByDescending(n => n)
            .FirstOrDefaultAsync(cancellationToken);

        int nextNumber = 1;
        if (maxNumber != null)
        {
            // Parse the number from the existing invoice number (e.g., "INV-2024-001" -> 1)
            var parts = maxNumber.Split('-');
            if (parts.Length == 3 && int.TryParse(parts[2], out var currentNumber))
            {
                nextNumber = currentNumber + 1;
            }
        }

        return $"INV-{year}-{nextNumber:D3}";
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

public class SendInvoiceCommandHandler : IRequestHandler<SendInvoiceCommand, InvoiceDto>
{
    private readonly ApplicationDbContext _context;
    private readonly IPdfService _pdfService;
    private readonly IEmailService _emailService;
    private readonly AppSettings _appSettings;

    public SendInvoiceCommandHandler(
        ApplicationDbContext context,
        IPdfService pdfService,
        IEmailService emailService,
        IOptions<AppSettings> appSettings)
    {
        _context = context;
        _pdfService = pdfService;
        _emailService = emailService;
        _appSettings = appSettings.Value;
    }

    public async Task<InvoiceDto> Handle(SendInvoiceCommand command, CancellationToken cancellationToken)
    {
        var invoice = await _context.Invoices
            .Include(i => i.Client)
            .Include(i => i.LineItems)
            .FirstOrDefaultAsync(i => i.Id == command.Id, cancellationToken)
            ?? throw new NotFoundException("Invoice", command.Id);

        // Only allow sending Draft or resending Sent invoices
        if (invoice.Status != InvoiceStatus.Draft && invoice.Status != InvoiceStatus.Sent)
        {
            throw new DomainException("Only draft or sent invoices can be sent");
        }

        // Generate PDF
        var pdfBytes = await _pdfService.GenerateInvoicePdfAsync(invoice.Id, cancellationToken);

        // Generate public link (full URL)
        var publicLink = $"{_appSettings.FrontendUrl}/pay/{invoice.PublicGuid}";

        // HTML encode user-supplied values to prevent XSS
        var encodedClientName = HttpUtility.HtmlEncode(invoice.Client.Name);
        var encodedInvoiceNumber = HttpUtility.HtmlEncode(invoice.InvoiceNumber);

        // Compose email
        var subject = $"Invoice {invoice.InvoiceNumber} from Freelancer Freedom";
        var htmlBody = $@"
            <html>
            <body style='font-family: Arial, sans-serif;'>
                <h2>Invoice {encodedInvoiceNumber}</h2>
                <p>Dear {encodedClientName},</p>
                <p>Please find attached your invoice for <strong>{invoice.Total:C}</strong>.</p>
                <p>
                    <strong>Issue Date:</strong> {invoice.IssueDate:MMMM dd, yyyy}<br/>
                    {(invoice.DueDate.HasValue ? $"<strong>Due Date:</strong> {invoice.DueDate:MMMM dd, yyyy}" : "")}
                </p>
                <p>You can view and pay this invoice online by clicking the link below:</p>
                <p><a href='{publicLink}' style='background-color: #4F46E5; color: white; padding: 12px 24px; text-decoration: none; border-radius: 4px;'>View Invoice</a></p>
                <p>Thank you for your business!</p>
            </body>
            </html>";

        // Send email
        await _emailService.SendInvoiceEmailAsync(
            invoice.Client.Email,
            invoice.Client.Name,
            subject,
            htmlBody,
            pdfBytes,
            $"{invoice.InvoiceNumber}.pdf",
            cancellationToken);

        // Update status to Sent if it was Draft
        if (invoice.Status == InvoiceStatus.Draft)
        {
            invoice.Status = InvoiceStatus.Sent;
            await _context.SaveChangesAsync(cancellationToken);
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
