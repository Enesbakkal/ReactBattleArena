using MediatR;
using Microsoft.EntityFrameworkCore;
using ReactBattleArena.Application.Abstractions;
using ReactBattleArena.Domain.Users;
using System.Net.ServerSentEvents;

namespace ReactBattleArena.Application.Battles.Queries;

public sealed class GetMyBattlesQueryHandler
    : IRequestHandler<GetMyBattlesQuery, IReadOnlyList<BattleSummaryDto>>
{
    private readonly IApplicationDbContext _db;

    public GetMyBattlesQueryHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<BattleSummaryDto>> Handle(
        GetMyBattlesQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        // Math.Max(1, page) negatif veya 0 sayfayı 1 yapar. Math.Clamp(pageSize, 1, 100) istemci pageSize=100000 dese bile dilimi 100’de keser.

        return await _db.Battles
            .AsNoTracking()
            .Where(b =>
                b.InitiatorUserId == request.UserId
                || b.OpponentUserId == request.UserId)
            .OrderByDescending(b => b.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new BattleSummaryDto(
                b.Id,
                b.Outcome.ToString(),
                b.TurnCount,
                b.IsSystemOpponent,
                b.IsHighlighted,
                b.CreatedAtUtc,
                _db.Users
                    .Where(u => u.Id == b.InitiatorUserId)
                    .Select(u => u.UserName)
                    .FirstOrDefault() ?? "",
                b.IsSystemOpponent || b.OpponentUserId == null
                    ? "System"
                    : _db.Users
                        .Where(u => u.Id == b.OpponentUserId)
                        .Select(u => u.UserName)
                        .FirstOrDefault() ?? "System",
                _db.Teams
                    .Where(t => t.Id == b.InitiatorTeamId)
                    .Select(t => t.Name)
                    .FirstOrDefault() ?? "",
                b.IsSystemOpponent || b.OpponentTeamId == null
                    ? "System"
                    : _db.Teams
                        .Where(t => t.Id == b.OpponentTeamId)
                        .Select(t => t.Name)
                        .FirstOrDefault() ?? "System"))
            .ToListAsync(cancellationToken);
        //Bu satırda zoro başlatan, robin rakip.IsSystemOpponent 0, yani sistem dizilimi değil. GET cevabı bu yüzden zoro’da duruyor.
        //Where şunu sorar: bu Battle satırında InitiatorUserId sen misin, yoksa OpponentUserId sen misin? İkisinden biri sensen satır listeye girer.
        //zoro ile GET → InitiatorUserId zoro → satır gelir.
        //robin ile GET → OpponentUserId robin → aynı id onun listesinde de gelir. İki kullanıcı, bir dövüş.
        //Sistem dizilimi ayrı durum. O zaman OpponentUserId boş kalır, IsSystemOpponent true olur.Boş OpponentUserId hiçbir kullanıcıya eşit olmaz. 
        //Satırı yalnız başlatan görür. Karşıda bir User satırı olmadığı için “rakibin geçmişi” diye ikinci bir liste yoktur.
    }
}