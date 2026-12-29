using MediatR;
using Microsoft.EntityFrameworkCore;
using ReactBattleArena.Application.Abstractions;
using ReactBattleArena.Domain.Battles;

namespace ReactBattleArena.Application.Dashboard.Queries;

public sealed class GetDashboardOverviewQueryHandler
    : IRequestHandler<GetDashboardOverviewQuery, DashboardOverviewDto>
{
    private readonly IApplicationDbContext _db;

    public GetDashboardOverviewQueryHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardOverviewDto> Handle(
        GetDashboardOverviewQuery request,
        CancellationToken cancellationToken)
    {
        var universes = await (
            from member in _db.TeamMembers.AsNoTracking()
            join character in _db.Characters.AsNoTracking()
                on member.CharacterId equals character.Id
            group member by character.Universe into grouped
            orderby grouped.Count() descending, grouped.Key
            select new DashboardUniverseDto(
                grouped.Key,
                grouped.Count()))
            .Take(5)
            .ToListAsync(cancellationToken);

        var recentRows = await _db.Battles
            .AsNoTracking()
            .OrderByDescending(b => b.CreatedAtUtc)
            .Take(8)
            .Select(b => new
            {
                b.Id,
                b.Outcome,
                b.CreatedAtUtc,
                InitiatorUserName = _db.Users
                    .Where(u => u.Id == b.InitiatorUserId)
                    .Select(u => u.UserName)
                    .FirstOrDefault() ?? "",
                OpponentUserName = b.IsSystemOpponent || b.OpponentUserId == null
                    ? "System"
                    : _db.Users
                        .Where(u => u.Id == b.OpponentUserId)
                        .Select(u => u.UserName)
                        .FirstOrDefault() ?? "System",
            })
            .ToListAsync(cancellationToken);

        var recentBattles = recentRows
            .Select(b => new DashboardRecentBattleDto(
                b.Id,
                b.InitiatorUserName,
                b.OpponentUserName,
                WinnerName(b.Outcome, b.InitiatorUserName, b.OpponentUserName),
                b.Outcome.ToString(),
                b.CreatedAtUtc))
            .ToList();

        var topTeams = await (
            from team in _db.Teams.AsNoTracking()
            join owner in _db.Users.AsNoTracking()
                on team.OwnerUserId equals owner.Id
            where team.MemberCount == 5
            orderby team.PowerSum descending, team.Name
            select new DashboardTopTeamDto(
                team.Id,
                team.Name,
                owner.UserName,
                team.PowerSum))
            .Take(5)
            .ToListAsync(cancellationToken);

        var outcomeRows = await _db.Battles
            .AsNoTracking()
            .GroupBy(b => b.Outcome)
            .Select(g => new
            {
                Outcome = g.Key,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        var outcomes = new[]
            {
                BattleOutcome.InitiatorWin,
                BattleOutcome.OpponentWin,
                BattleOutcome.Draw
            }
            .Select(outcome => new DashboardOutcomeDto(
                outcome.ToString(),
                outcomeRows.FirstOrDefault(x => x.Outcome == outcome)?.Count ?? 0))
            .Where(x => x.Count > 0)
            .ToList();

        var rarityRows = await _db.Characters
            .AsNoTracking()
            .GroupBy(c => c.Rarity)
            .Select(g => new
            {
                Rarity = g.Key,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        var rarities = Enumerable.Range(1, 5)
            .Select(rarity => new DashboardRarityDto(
                rarity,
                rarityRows.FirstOrDefault(x => x.Rarity == rarity)?.Count ?? 0))
            .Where(x => x.Count > 0)
            .ToList();

        var points = await _db.Users
    .AsNoTracking()
    .Where(u => u.Id == request.UserId)
    .Select(u => u.Points)
    .FirstOrDefaultAsync(cancellationToken);

        var myBattles = _db.Battles
            .AsNoTracking()
            .Where(b => !b.IsSystemOpponent &&
                        (b.InitiatorUserId == request.UserId ||
                         b.OpponentUserId == request.UserId));

        var wins = await myBattles.CountAsync(
            b => (b.InitiatorUserId == request.UserId &&
                  b.Outcome == BattleOutcome.InitiatorWin) ||
                 (b.OpponentUserId == request.UserId &&
                  b.Outcome == BattleOutcome.OpponentWin),
            cancellationToken);

        var losses = await myBattles.CountAsync(
            b => (b.InitiatorUserId == request.UserId &&
                  b.Outcome == BattleOutcome.OpponentWin) ||
                 (b.OpponentUserId == request.UserId &&
                  b.Outcome == BattleOutcome.InitiatorWin),
            cancellationToken);

        var draws = await myBattles.CountAsync(
            b => b.Outcome == BattleOutcome.Draw,
            cancellationToken);

        var score = new DashboardScoreDto(points, wins, losses, draws);

        return new DashboardOverviewDto(
            universes,
            recentBattles,
            topTeams,
            outcomes,
            rarities,
            score);
    }

    private static string WinnerName(
        BattleOutcome outcome,
        string initiatorUserName,
        string opponentUserName)
    {
        return outcome switch
        {
            BattleOutcome.InitiatorWin => initiatorUserName,
            BattleOutcome.OpponentWin => opponentUserName,
            _ => "Draw",
        };
    }
}
