using FreelancerFreedom.Application.Dashboard.DTOs;
using FreelancerFreedom.Application.Dashboard.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FreelancerFreedom.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly IMediator _mediator;

    public DashboardController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Get dashboard metrics and recent invoices
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(DashboardDataDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardDataDto>> GetDashboardData(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetDashboardDataQuery(), cancellationToken);
        return Ok(result);
    }
}
