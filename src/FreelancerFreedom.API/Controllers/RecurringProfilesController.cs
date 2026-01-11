using FreelancerFreedom.Application.RecurringProfiles.Commands;
using FreelancerFreedom.Application.RecurringProfiles.DTOs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FreelancerFreedom.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class RecurringProfilesController : ControllerBase
{
    private readonly IMediator _mediator;

    public RecurringProfilesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Get all recurring profiles for the current tenant
    /// </summary>
    /// <param name="activeOnly">Optional filter to only show active profiles</param>
    [HttpGet]
    [ProducesResponseType(typeof(RecurringProfileListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<RecurringProfileListResponse>> GetRecurringProfiles(
        [FromQuery] bool? activeOnly,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetRecurringProfilesQuery(activeOnly), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Get a specific recurring profile by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(RecurringProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecurringProfileDto>> GetRecurringProfile(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetRecurringProfileByIdQuery(id), cancellationToken);

        if (result == null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    /// <summary>
    /// Create a new recurring profile
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RecurringProfileDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RecurringProfileDto>> CreateRecurringProfile(
        [FromBody] CreateRecurringProfileRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new CreateRecurringProfileCommand(request), cancellationToken);
        return CreatedAtAction(nameof(GetRecurringProfile), new { id = result.Id }, result);
    }

    /// <summary>
    /// Update an existing recurring profile
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(RecurringProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecurringProfileDto>> UpdateRecurringProfile(
        Guid id,
        [FromBody] UpdateRecurringProfileRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new UpdateRecurringProfileCommand(id, request), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Update the status of a recurring profile (pause/resume/end)
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(RecurringProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecurringProfileDto>> UpdateRecurringProfileStatus(
        Guid id,
        [FromBody] UpdateRecurringProfileStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new UpdateRecurringProfileStatusCommand(id, request), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Delete (soft delete) a recurring profile
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteRecurringProfile(Guid id, CancellationToken cancellationToken)
    {
        await _mediator.Send(new DeleteRecurringProfileCommand(id), cancellationToken);
        return NoContent();
    }
}
