using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using ReactBattleArena.Application.Abstractions;
using ReactBattleArena.Application.Battles.Queries;
using ReactBattleArena.Domain.Battles;
using System.Net.ServerSentEvents;
using System.Runtime.Intrinsics.X86;
using static System.Net.WebRequestMethods;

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

        return new DashboardOverviewDto(universes, recentBattles, topTeams);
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

//Evren sorgusu katalogdaki karakter sayısını saymaz.Takıma yazılmış her yuvayı sayar.
//Aynı karakter iki takımda varsa iki kez sayılır. “Takımlarda en çok hangi evren kullanılıyor” sorusu budur.
//Son dövüşlerde Where ile kullanıcı süzülmez. GetMyBattlesQueryHandler kullanıcı süzer; bu handler süzmez.İsim okuma aynıdır: Users.UserName, sistem rakibinde "System".
//WinnerName outcome enum’una bakar.InitiatorWin ise başlatanın adı, OpponentWin ise rakibin adı, diğer durumda Draw.
//Güçlü takım listesine yalnız 5 üyesi dolu takım girer. Boş veya yarım takım PowerSum düşük olsa da yarışa girmez; dolu takım kuralı Arena ile aynıdır.
//MediatR bu handler’ı ayrıca kaydetmez.