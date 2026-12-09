using MediatR;
using Microsoft.EntityFrameworkCore;
using ReactBattleArena.Application.Abstractions;

namespace ReactBattleArena.Application.Battles.Queries;

public sealed class GetHighlightedBattlesQueryHandler
    : IRequestHandler<GetHighlightedBattlesQuery, IReadOnlyList<BattleSummaryDto>>
{
    private readonly IApplicationDbContext _db;

    public GetHighlightedBattlesQueryHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<BattleSummaryDto>> Handle(
        GetHighlightedBattlesQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        return await _db.Battles
            .AsNoTracking()
            .Where(b => b.IsHighlighted)
            .OrderByDescending(b => b.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new BattleSummaryDto(
                b.Id,
                b.Outcome.ToString(),
                b.TurnCount,
                b.IsSystemOpponent,
                b.IsHighlighted,
                b.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }
}