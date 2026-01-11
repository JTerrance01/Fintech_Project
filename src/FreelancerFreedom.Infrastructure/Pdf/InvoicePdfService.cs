using FreelancerFreedom.Core.Entities;
using FreelancerFreedom.Core.Interfaces;
using FreelancerFreedom.Infrastructure.Data;
using FreelancerFreedom.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FreelancerFreedom.Infrastructure.Pdf;

public class InvoicePdfService : IPdfService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public InvoicePdfService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;

        // Configure QuestPDF license (Community license for open source)
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<byte[]> GenerateInvoicePdfAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        // Fetch invoice with related data, bypassing tenant filter for public access
        var invoice = await _context.Invoices
            .IgnoreQueryFilters()
            .Include(i => i.Client)
            .Include(i => i.LineItems)
            .FirstOrDefaultAsync(i => i.Id == invoiceId, cancellationToken);

        if (invoice == null)
        {
            throw new InvalidOperationException($"Invoice with ID {invoiceId} not found");
        }

        // Get freelancer info
        var freelancer = await _userManager.FindByIdAsync(invoice.TenantId.ToString());
        var freelancerName = freelancer?.BusinessName ?? freelancer?.FullName ?? "Freelancer";

        var document = new InvoiceDocument(invoice, freelancerName);
        return document.GeneratePdf();
    }
}

public class InvoiceDocument : IDocument
{
    private readonly Invoice _invoice;
    private readonly string _freelancerName;

    public InvoiceDocument(Invoice invoice, string freelancerName)
    {
        _invoice = invoice;
        _freelancerName = freelancerName;
    }

    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.DefaultTextStyle(x => x.FontSize(10));

            page.Header().Element(ComposeHeader);
            page.Content().Element(ComposeContent);
            page.Footer().Element(ComposeFooter);
        });
    }

    private void ComposeHeader(IContainer container)
    {
        container.Row(row =>
        {
            row.RelativeItem().Column(column =>
            {
                column.Item()
                    .Text(_freelancerName)
                    .FontSize(20)
                    .Bold()
                    .FontColor(Colors.Indigo.Medium);

                column.Item().Text("Invoice").FontSize(14).SemiBold();
            });

            row.ConstantItem(150).Column(column =>
            {
                column.Item().AlignRight().Text($"Invoice #: {_invoice.InvoiceNumber}").Bold();
                column.Item().AlignRight().Text($"Date: {_invoice.IssueDate:MMM dd, yyyy}");
                if (_invoice.DueDate.HasValue)
                {
                    column.Item().AlignRight().Text($"Due: {_invoice.DueDate:MMM dd, yyyy}");
                }
                column.Item().AlignRight().Text($"Status: {_invoice.Status}").Bold();
            });
        });
    }

    private void ComposeContent(IContainer container)
    {
        container.PaddingVertical(20).Column(column =>
        {
            // Bill To section
            column.Item().Element(ComposeBillTo);

            column.Item().PaddingVertical(10);

            // Line items table
            column.Item().Element(ComposeTable);

            column.Item().PaddingVertical(10);

            // Totals
            column.Item().Element(ComposeTotals);

            // Notes
            if (!string.IsNullOrEmpty(_invoice.Notes))
            {
                column.Item().PaddingTop(20).Element(ComposeNotes);
            }
        });
    }

    private void ComposeBillTo(IContainer container)
    {
        container.Background(Colors.Grey.Lighten4).Padding(10).Column(column =>
        {
            column.Item().Text("Bill To:").SemiBold();
            column.Item().Text(_invoice.Client.Name).Bold();
            if (!string.IsNullOrEmpty(_invoice.Client.Company))
            {
                column.Item().Text(_invoice.Client.Company);
            }
            column.Item().Text(_invoice.Client.Email);
            if (!string.IsNullOrEmpty(_invoice.Client.Address))
            {
                column.Item().Text(_invoice.Client.Address);
            }
        });
    }

    private void ComposeTable(IContainer container)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(4); // Description
                columns.ConstantColumn(60); // Qty
                columns.ConstantColumn(80); // Rate
                columns.ConstantColumn(80); // Amount
            });

            // Header
            table.Header(header =>
            {
                header.Cell().Background(Colors.Indigo.Medium).Padding(5)
                    .Text("Description").FontColor(Colors.White).SemiBold();
                header.Cell().Background(Colors.Indigo.Medium).Padding(5).AlignCenter()
                    .Text("Qty").FontColor(Colors.White).SemiBold();
                header.Cell().Background(Colors.Indigo.Medium).Padding(5).AlignRight()
                    .Text("Rate").FontColor(Colors.White).SemiBold();
                header.Cell().Background(Colors.Indigo.Medium).Padding(5).AlignRight()
                    .Text("Amount").FontColor(Colors.White).SemiBold();
            });

            // Rows
            foreach (var item in _invoice.LineItems)
            {
                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5)
                    .Text(item.Description);
                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignCenter()
                    .Text(item.Quantity.ToString("N2"));
                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight()
                    .Text(FormatCurrency(item.Rate));
                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5).AlignRight()
                    .Text(FormatCurrency(item.Total));
            }
        });
    }

    private void ComposeTotals(IContainer container)
    {
        container.AlignRight().Width(200).Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Text("Subtotal:");
                row.ConstantItem(80).AlignRight().Text(FormatCurrency(_invoice.Subtotal));
            });

            if (_invoice.TaxRate > 0)
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Text($"Tax ({_invoice.TaxRate * 100:N2}%):");
                    row.ConstantItem(80).AlignRight().Text(FormatCurrency(_invoice.TaxAmount));
                });
            }

            column.Item().PaddingTop(5).BorderTop(1).BorderColor(Colors.Grey.Medium).Row(row =>
            {
                row.RelativeItem().Text("Total:").Bold().FontSize(12);
                row.ConstantItem(80).AlignRight().Text(FormatCurrency(_invoice.Total)).Bold().FontSize(12);
            });
        });
    }

    private void ComposeNotes(IContainer container)
    {
        container.Background(Colors.Grey.Lighten4).Padding(10).Column(column =>
        {
            column.Item().Text("Notes:").SemiBold();
            column.Item().Text(_invoice.Notes);
        });
    }

    private void ComposeFooter(IContainer container)
    {
        container.AlignCenter().Text(text =>
        {
            text.DefaultTextStyle(x => x.FontSize(8).FontColor(Colors.Grey.Medium));
            text.Span("Thank you for your business! • ");
            text.Span($"Generated on {DateTime.UtcNow:MMM dd, yyyy}");
        });
    }

    private static string FormatCurrency(decimal amount)
    {
        return amount.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("en-US"));
    }
}
