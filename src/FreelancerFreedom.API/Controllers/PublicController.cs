using FreelancerFreedom.Application.Payments.Commands;
using FreelancerFreedom.Application.Payments.DTOs;
using FreelancerFreedom.Core.Interfaces;
using FreelancerFreedom.Infrastructure.Data;
using FreelancerFreedom.Infrastructure.Identity;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace FreelancerFreedom.API.Controllers;

/// <summary>
/// Public endpoints that don't require authentication.
/// Used for guest access to view and pay invoices.
/// </summary>
[AllowAnonymous]
[EnableRateLimiting("PublicEndpoints")]
[ApiController]
[Route("api/[controller]")]
public class PublicController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IPdfService _pdfService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IMediator _mediator;

    public PublicController(
        ApplicationDbContext context,
        IPdfService pdfService,
        UserManager<ApplicationUser> userManager,
        IMediator mediator)
    {
        _context = context;
        _pdfService = pdfService;
        _userManager = userManager;
        _mediator = mediator;
    }

    /// <summary>
    /// Get invoice by public GUID (no auth required)
    /// </summary>
    [HttpGet("invoices/{publicGuid:guid}")]
    [ProducesResponseType(typeof(PublicInvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublicInvoiceDto>> GetPublicInvoice(
        Guid publicGuid,
        CancellationToken cancellationToken)
    {
        var invoice = await _context.Invoices
            .IgnoreQueryFilters() // Bypass tenant filter for public access
            .Include(i => i.Client)
            .Include(i => i.LineItems)
            .FirstOrDefaultAsync(i => i.PublicGuid == publicGuid, cancellationToken);

        if (invoice == null)
        {
            return NotFound();
        }

        // Get freelancer info
        var freelancer = await _userManager.FindByIdAsync(invoice.TenantId.ToString());
        var freelancerName = freelancer?.BusinessName ?? freelancer?.FullName ?? "Freelancer";

        var dto = new PublicInvoiceDto(
            invoice.Id,
            invoice.PublicGuid,
            invoice.InvoiceNumber,
            invoice.Status.ToString(),
            invoice.IssueDate,
            invoice.DueDate,
            invoice.Notes,
            invoice.TaxRate,
            invoice.Subtotal,
            invoice.TaxAmount,
            invoice.Total,
            new PublicClientDto(invoice.Client.Name, invoice.Client.Email, invoice.Client.Company),
            freelancerName,
            invoice.LineItems.Select(li => new PublicLineItemDto(
                li.Description,
                li.Quantity,
                li.Rate,
                li.Total
            )).ToList()
        );

        return Ok(dto);
    }

    /// <summary>
    /// Download invoice PDF by public GUID (no auth required)
    /// </summary>
    [HttpGet("invoices/{publicGuid:guid}/pdf")]
    [EnableRateLimiting("PdfGeneration")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPublicInvoicePdf(
        Guid publicGuid,
        CancellationToken cancellationToken)
    {
        var invoice = await _context.Invoices
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(i => i.PublicGuid == publicGuid, cancellationToken);

        if (invoice == null)
        {
            return NotFound();
        }

        var pdfBytes = await _pdfService.GenerateInvoicePdfAsync(invoice.Id, cancellationToken);
        return File(pdfBytes, "application/pdf", $"{invoice.InvoiceNumber}.pdf");
    }

    /// <summary>
    /// Create a Stripe PaymentIntent for an invoice (no auth required)
    /// </summary>
    [HttpPost("invoices/{publicGuid:guid}/payment-intent")]
    [ProducesResponseType(typeof(CreatePaymentIntentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CreatePaymentIntentResponse>> CreatePaymentIntent(
        Guid publicGuid,
        CancellationToken cancellationToken)
    {
        // Find invoice by public GUID
        var invoice = await _context.Invoices
            .IgnoreQueryFilters()
            .Where(i => i.PublicGuid == publicGuid)
            .Select(i => new { i.Id })
            .FirstOrDefaultAsync(cancellationToken);

        if (invoice == null)
        {
            return NotFound();
        }

        var request = new CreatePaymentIntentRequest(invoice.Id);
        var result = await _mediator.Send(new CreatePaymentIntentCommand(request), cancellationToken);

        return Ok(result);
    }
}

// DTOs for public invoice access
public record PublicInvoiceDto(
    Guid Id,
    Guid PublicGuid,
    string InvoiceNumber,
    string Status,
    DateTime IssueDate,
    DateTime? DueDate,
    string? Notes,
    decimal TaxRate,
    decimal Subtotal,
    decimal TaxAmount,
    decimal Total,
    PublicClientDto Client,
    string FreelancerName,
    List<PublicLineItemDto> LineItems
);

public record PublicClientDto(
    string Name,
    string Email,
    string? Company
);

public record PublicLineItemDto(
    string Description,
    decimal Quantity,
    decimal Rate,
    decimal Total
);
