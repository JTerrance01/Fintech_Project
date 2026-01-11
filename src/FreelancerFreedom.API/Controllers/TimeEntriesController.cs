using FreelancerFreedom.Application.Invoices.DTOs;
using FreelancerFreedom.Application.TimeEntries.Commands;
using FreelancerFreedom.Application.TimeEntries.DTOs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FreelancerFreedom.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TimeEntriesController : ControllerBase
{
    private readonly IMediator _mediator;

    public TimeEntriesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Get all time entries for the current tenant
    /// </summary>
    /// <param name="isBilled">Optional filter by billed status</param>
    /// <param name="clientId">Optional filter by client</param>
    [HttpGet]
    [ProducesResponseType(typeof(TimeEntryListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TimeEntryListResponse>> GetTimeEntries(
        [FromQuery] bool? isBilled,
        [FromQuery] Guid? clientId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetTimeEntriesQuery(isBilled, clientId), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Get a specific time entry by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TimeEntryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TimeEntryDto>> GetTimeEntry(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetTimeEntryByIdQuery(id), cancellationToken);

        if (result == null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    /// <summary>
    /// Get the currently active timer (if any)
    /// </summary>
    [HttpGet("active")]
    [ProducesResponseType(typeof(TimeEntryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult<TimeEntryDto?>> GetActiveTimer(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetActiveTimerQuery(), cancellationToken);

        if (result == null)
        {
            return NoContent();
        }

        return Ok(result);
    }

    /// <summary>
    /// Create a new time entry (manual entry)
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(TimeEntryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TimeEntryDto>> CreateTimeEntry(
        [FromBody] CreateTimeEntryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new CreateTimeEntryCommand(request), cancellationToken);
        return CreatedAtAction(nameof(GetTimeEntry), new { id = result.Id }, result);
    }

    /// <summary>
    /// Update an existing time entry
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TimeEntryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TimeEntryDto>> UpdateTimeEntry(
        Guid id,
        [FromBody] UpdateTimeEntryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new UpdateTimeEntryCommand(id, request), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Delete a time entry
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DeleteTimeEntry(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteTimeEntryCommand(id), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Start a new timer for a client (auto-stops any running timer)
    /// </summary>
    [HttpPost("start")]
    [ProducesResponseType(typeof(StartTimerResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<StartTimerResponse>> StartTimer(
        [FromBody] StartTimerRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new StartTimerCommand(request), cancellationToken);
        return CreatedAtAction(nameof(GetTimeEntry), new { id = result.NewTimer.Id }, result);
    }

    /// <summary>
    /// Stop a running timer and add description
    /// </summary>
    [HttpPost("{id:guid}/stop")]
    [ProducesResponseType(typeof(TimeEntryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TimeEntryDto>> StopTimer(
        Guid id,
        [FromBody] StopTimerRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new StopTimerCommand(id, request), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Convert selected time entries to a new invoice
    /// </summary>
    [HttpPost("convert-to-invoice")]
    [ProducesResponseType(typeof(InvoiceDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<InvoiceDto>> ConvertToInvoice(
        [FromBody] ConvertToInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new ConvertTimeEntriesToInvoiceCommand(request), cancellationToken);
        return CreatedAtAction(
            actionName: "GetInvoice",
            controllerName: "Invoices",
            routeValues: new { id = result.Id },
            value: result);
    }
}
