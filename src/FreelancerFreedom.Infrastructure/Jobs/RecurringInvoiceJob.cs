using FreelancerFreedom.Core.Entities;
using FreelancerFreedom.Core.Enums;
using FreelancerFreedom.Core.Interfaces;
using FreelancerFreedom.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FreelancerFreedom.Infrastructure.Jobs;

public interface IRecurringInvoiceJob
{
    Task ProcessDueRecurringProfilesAsync(CancellationToken cancellationToken = default);
}

public class RecurringInvoiceJob : IRecurringInvoiceJob
{
    private readonly ApplicationDbContext _context;
    private readonly IPdfService _pdfService;
    private readonly IEmailService _emailService;
    private readonly ILogger<RecurringInvoiceJob> _logger;
    private readonly string _baseUrl;

    public RecurringInvoiceJob(
        ApplicationDbContext context,
        IPdfService pdfService,
        IEmailService emailService,
        ILogger<RecurringInvoiceJob> logger,
        IConfiguration configuration)
    {
        _context = context;
        _pdfService = pdfService;
        _emailService = emailService;
        _logger = logger;
        _baseUrl = configuration["Application:BaseUrl"] ?? "https://localhost:5001";
    }

    public async Task ProcessDueRecurringProfilesAsync(CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow.Date;

        // Get all active profiles that are due today or earlier
        var dueProfiles = await _context.RecurringProfiles
            .IgnoreQueryFilters() // Process all tenants
            .Include(r => r.Client)
            .Where(r => r.Status == RecurringProfileStatus.Active
                     && r.NextRunDate.Date <= today
                     && (r.EndDate == null || r.EndDate > today))
            .ToListAsync(cancellationToken);

        _logger.LogInformation("Found {Count} recurring profiles due for processing", dueProfiles.Count);

        foreach (var profile in dueProfiles)
        {
            try
            {
                await ProcessProfileAsync(profile, cancellationToken);
            }
            catch (Exception ex)
            {
                // Log error but continue processing other profiles (Passive Failure Mode)
                _logger.LogError(ex, "Failed to process recurring profile {ProfileId}", profile.Id);

                // Update profile with error info (don't increment date)
                profile.LastRunStatus = LastRunStatus.Failed;
                profile.LastRunError = ex.Message;
                profile.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync(cancellationToken);
            }
        }
    }

    private async Task ProcessProfileAsync(RecurringProfile profile, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Processing recurring profile {ProfileId} for client {ClientName}",
            profile.Id, profile.Client.Name);

        // Generate invoice number
        var invoiceNumber = await GenerateInvoiceNumber(profile.TenantId, cancellationToken);

        // Create the invoice
        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            TenantId = profile.TenantId,
            InvoiceNumber = invoiceNumber,
            Status = InvoiceStatus.Draft,
            ClientId = profile.ClientId,
            IssueDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(30), // Default 30 day payment terms
            Notes = $"Generated from recurring profile: {profile.Name}",
            TaxRate = 0
        };

        // Add line item from profile
        var lineItem = new InvoiceLineItem
        {
            Id = Guid.NewGuid(),
            InvoiceId = invoice.Id,
            Description = profile.Description,
            Quantity = 1,
            Rate = profile.Amount
        };

        invoice.LineItems.Add(lineItem);

        _context.Invoices.Add(invoice);

        // Update the recurring profile
        profile.LastRunDate = DateTime.UtcNow;
        profile.LastRunStatus = LastRunStatus.Success;
        profile.LastRunError = null;
        profile.NextRunDate = CalculateNextRunDate(profile.NextRunDate, profile.Interval);
        profile.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Created invoice {InvoiceNumber} from recurring profile {ProfileId}",
            invoiceNumber, profile.Id);

        // Generate PDF
        try
        {
            var pdfBytes = await _pdfService.GenerateInvoicePdfAsync(invoice.Id, cancellationToken);
            _logger.LogInformation("Generated PDF for invoice {InvoiceNumber}", invoiceNumber);

            // Build email content
            var subject = $"Invoice {invoiceNumber} from Recurring Profile";
            var publicLink = $"{_baseUrl}/pay/{invoice.PublicGuid}";
            var htmlBody = $@"
                <html>
                <body>
                    <h1>Invoice {invoiceNumber}</h1>
                    <p>Dear {profile.Client.Name},</p>
                    <p>Please find attached your invoice for <strong>${invoice.Total:N2}</strong>.</p>
                    <p>
                        <strong>Issue Date:</strong> {invoice.IssueDate:MMMM dd, yyyy}<br/>
                        <strong>Due Date:</strong> {invoice.DueDate:MMMM dd, yyyy}
                    </p>
                    <p>You can view and pay this invoice online by clicking the link below:</p>
                    <p><a href='{publicLink}' style='background-color: #4F46E5; color: white; padding: 12px 24px; text-decoration: none; border-radius: 4px;'>View Invoice</a></p>
                    <p>Thank you for your business!</p>
                </body>
                </html>";

            // Send email
            await _emailService.SendInvoiceEmailAsync(
                profile.Client.Email,
                profile.Client.Name,
                subject,
                htmlBody,
                pdfBytes,
                $"{invoiceNumber}.pdf",
                cancellationToken);

            // Update invoice status to Sent
            invoice.Status = InvoiceStatus.Sent;
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Sent invoice {InvoiceNumber} to {Email}", invoiceNumber, profile.Client.Email);
        }
        catch (Exception ex)
        {
            // Invoice was created but email/PDF failed - log but don't fail the whole process
            _logger.LogWarning(ex, "Failed to send invoice {InvoiceNumber} email, invoice remains in Draft status", invoiceNumber);
        }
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

    private static DateTime CalculateNextRunDate(DateTime currentRunDate, RecurringInterval interval)
    {
        return interval switch
        {
            RecurringInterval.Weekly => currentRunDate.AddDays(7),
            RecurringInterval.Monthly => currentRunDate.AddMonths(1),
            RecurringInterval.Annually => currentRunDate.AddYears(1),
            _ => currentRunDate.AddMonths(1)
        };
    }
}
