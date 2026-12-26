using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReactBattleArena.Application.Dashboard.Queries;

namespace ReactBattleArena.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class DashboardController : ControllerBase
{
    private readonly IMediator _mediator;

    public DashboardController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("map")]
    [ProducesResponseType(typeof(IReadOnlyList<DashboardMapPinDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DashboardMapPinDto>>> GetMap(
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetDashboardMapQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpGet("leaders")]
    [ProducesResponseType(typeof(DashboardLeadersDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardLeadersDto>> GetLeaders(
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetDashboardLeadersQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpGet("overview")]
    [ProducesResponseType(typeof(DashboardOverviewDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardOverviewDto>> GetOverview(
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetDashboardOverviewQuery(), cancellationToken);
        return Ok(result);
    }
}