using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReactBattleArena.Application.Dashboard.Queries;
using System.Security.Claims;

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

    private bool TryGetUserId(out Guid userId)
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");
        return Guid.TryParse(idValue, out userId);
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
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<DashboardOverviewDto>> GetOverview(
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _mediator.Send(
            new GetDashboardOverviewQuery(userId),
            cancellationToken);
        return Ok(result);
    }
}