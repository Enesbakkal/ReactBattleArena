using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReactBattleArena.Api.Authorization;
using ReactBattleArena.Api.Contracts;
using ReactBattleArena.Application.Battles.Commands;
using ReactBattleArena.Application.Battles.Queries;
using ReactBattleArena.Domain.Authorization;
using System.Security.Claims;
using ReactBattleArena.Api.Authorization;
using ReactBattleArena.Domain.Authorization;


namespace ReactBattleArena.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class BattlesController : ControllerBase
{
    private readonly IMediator _mediator;

    public BattlesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    private bool TryGetUserId(out Guid userId)
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");
        return Guid.TryParse(idValue, out userId);
    }

    [HttpPost]
    [ProducesResponseType(typeof(BattleDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BattleDetailDto>> Create(
        [FromBody] CreateBattleRequest body,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _mediator.Send(
            new CreateBattleCommand(userId, body.TeamId),
            cancellationToken);

        return result.Status switch
        {
            CreateBattleStatus.Ok => Ok(result.Battle),
            CreateBattleStatus.TeamNotFound => NotFound(),
            CreateBattleStatus.TeamIncomplete => BadRequest(new { error = "Team must have 5 characters." }),
            CreateBattleStatus.CatalogTooSmall => BadRequest(new { error = "Not enough characters for a system lineup." }),
            _ => BadRequest(),
        };
    }
    // Teams’teki TryGetUserId ile aynı. POST /api/battles + Bearer. MediatR kaydı AddApplication ile otomatik; ayrı DI satırı yok.

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<BattleSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BattleSummaryDto>>> GetMine(
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20,
    CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _mediator.Send(
            new GetMyBattlesQuery(userId, page, pageSize),
            cancellationToken);

        return Ok(result);
    }
    //TryGetUserId POST’takiyle aynı.Bearer’daki NameIdentifier Guid’e çevrilir. Query’ye UserId olarak gider. 
    //Body yok. page ve pageSize URL’den gelir. Gönderilmezse 1 ve 20.
    //ASP.NET eşlemesi: GET https://localhost:7275/api/battles?page=1&pageSize=20 + Bearer.
    //Dün yazdığın PvP dövüşü bu listede durmalı: sen başlatansan InitiatorUserId senin. Karşı kullanıcıyla login olursan aynı satır onun listesinde de çıkar, çünkü OpponentUserId odur.

    [HttpGet("highlights")]
    [ProducesResponseType(typeof(IReadOnlyList<BattleSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BattleSummaryDto>>> GetHighlights(
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 20,
    CancellationToken cancellationToken = default)
    {
        var result = await _mediator.Send(
            new GetHighlightedBattlesQuery(page, pageSize),
            cancellationToken);

        return Ok(result);
    }

    [HttpPut("{id:guid}/highlight")]
    [HasPermission(PermissionCodes.BattlesHighlight)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetHighlight(
    Guid id,
    [FromBody] SetBattleHighlightRequest body,
    CancellationToken cancellationToken)
    {
        var updated = await _mediator.Send(
            new SetBattleHighlightCommand(id, body.IsHighlighted),
            cancellationToken);

        return updated ? NoContent() : NotFound();
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BattleDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BattleDetailDto>> GetById(
    Guid id,
    CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized();

        var result = await _mediator.Send(
            new GetBattleByIdQuery(id, userId),
            cancellationToken);

        return result is null ? NotFound() : Ok(result);
    }
    // ASP.NET eşlemesi: GET https://localhost:7275/api/battles/7ad771b0-0a35-417b-a559-700593da2aff + zoro Bearer.
    // Route'taki guid id olur. JWT UserId olur. Cevap POST'taki gövdeyle aynı şekil. Event örneği: attackerName: "Sanji", targetName: "Eustass Kid", attackerSlot: 2, targetSlot: 2.
}