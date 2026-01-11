using FreelancerFreedom.Application.Invoices.Commands;
using FreelancerFreedom.Application.Invoices.DTOs;
using FreelancerFreedom.Core.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FreelancerFreedom.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class InvoicesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IPdfService _pdfService;

    public InvoicesController(IMediator mediator, IPdfService pdfService)
    {
        _mediator = mediator;
        _pdfService = pdfService;
    }

    /// <summary>
    /// Get all invoices for the current tenant
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(InvoiceListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<InvoiceListResponse>> GetInvoices(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetInvoicesQuery(), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Get a specific invoice by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InvoiceDto>> GetInvoice(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetInvoiceByIdQuery(id), cancellationToken);

        if (result == null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    /// <summary>
    /// Create a new invoice
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<InvoiceDto>> CreateInvoice(
        [FromBody] CreateInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new CreateInvoiceCommand(request), cancellationToken);
        return CreatedAtAction(nameof(GetInvoice), new { id = result.Id }, result);
    }

    /// <summary>
    /// Update an existing invoice (Draft only)
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InvoiceDto>> UpdateInvoice(
        Guid id,
        [FromBody] UpdateInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new UpdateInvoiceCommand(id, request), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Delete an invoice (Draft only)
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DeleteInvoice(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteInvoiceCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Update invoice status (Mark as Sent, Paid, etc.)
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InvoiceDto>> UpdateInvoiceStatus(
        Guid id,
        [FromBody] UpdateInvoiceStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new UpdateInvoiceStatusCommand(id, request), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Generate and download invoice PDF
    /// </summary>
    [HttpGet("{id:guid}/pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetInvoicePdf(Guid id, CancellationToken cancellationToken)
    {
        // Verify invoice exists for this tenant
        var invoice = await _mediator.Send(new GetInvoiceByIdQuery(id), cancellationToken);
        if (invoice == null)
        {
            return NotFound();
        }

        var pdfBytes = await _pdfService.GenerateInvoicePdfAsync(id, cancellationToken);
        return File(pdfBytes, "application/pdf", $"{invoice.InvoiceNumber}.pdf");
    }

    /// <summary>
    /// Send invoice via email with PDF attachment
    /// </summary>
    [HttpPost("{id:guid}/send")]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InvoiceDto>> SendInvoice(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new SendInvoiceCommand(id), cancellationToken);
        return Ok(result);
    }
}
