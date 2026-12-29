using MediatR;
using Microsoft.EntityFrameworkCore;
using ReactBattleArena.Application.Abstractions;
using ReactBattleArena.Application.Battles.Commands;
using System.Runtime.Intrinsics.X86;
using static System.Net.WebRequestMethods;

namespace ReactBattleArena.Application.Battles.Queries;

public sealed class GetBattleByIdQueryHandler
    : IRequestHandler<GetBattleByIdQuery, BattleDetailDto?>
{
    private readonly IApplicationDbContext _db;

    public GetBattleByIdQueryHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<BattleDetailDto?> Handle(
        GetBattleByIdQuery request,
        CancellationToken cancellationToken)
    {
        var battle = await _db.Battles
            .AsNoTracking()
            .FirstOrDefaultAsync(
                b => b.Id == request.BattleId
                     && (b.InitiatorUserId == request.UserId
                         || b.OpponentUserId == request.UserId
                         || b.IsHighlighted),
                cancellationToken);

        if (battle is null)
            return null;

        var fighters = await _db.BattleFighters
            .AsNoTracking()
            .Where(f => f.BattleId == battle.Id)
            .OrderBy(f => f.Side)
            .ThenBy(f => f.SlotIndex)
            .Select(f => new BattleFighterDto(
                f.Side.ToString(),
                f.SlotIndex,
                f.CharacterId,
                f.Name,
                f.Universe,
                f.Rarity,
                f.BaseAttack,
                f.BaseDefense,
                f.BaseSpeed,
                f.BaseHealth,
                f.BaseTechnique,
                f.BaseAccuracy,
                f.BaseForesight,
                f.ImageUrl))
            .ToListAsync(cancellationToken);

        var events = await _db.BattleEvents
            .AsNoTracking()
            .Where(e => e.BattleId == battle.Id)
            .OrderBy(e => e.Order)
            //.OrderBy(e => e.TurnNumber)
            //.ThenBy(e => e.Sequence)
            .ToListAsync(cancellationToken);

        var mapped = events.Select(e => new BattleEventDto(
            e.TurnNumber,
            e.Sequence,
            e.AttackerSide.ToString(),
            e.AttackerSlot,
            e.TargetSide.ToString(),
            e.TargetSlot,
            e.StrikeKind.ToString(),
            e.HitResult.ToString(),
            e.Damage,
            e.TargetRemainingHealth,
            fighters.First(f => f.Side == e.AttackerSide.ToString() && f.SlotIndex == e.AttackerSlot).Name,
            fighters.First(f => f.Side == e.TargetSide.ToString() && f.SlotIndex == e.TargetSlot).Name,
            e.Order))
            .ToList();

        var initiatorTeamName = await _db.Teams
    .Where(t => t.Id == battle.InitiatorTeamId)
    .Select(t => t.Name)
    .FirstAsync(cancellationToken);

        var opponentTeamName = battle.OpponentTeamId is Guid oppTeamId
            ? await _db.Teams.Where(t => t.Id == oppTeamId).Select(t => t.Name).FirstAsync(cancellationToken)
            : "System";

        return new BattleDetailDto(
            battle.Id,
            (BattleOutcomeDto)(int)battle.Outcome,
            battle.TurnCount,
            battle.IsSystemOpponent,
            fighters,
            mapped,
            initiatorTeamName,
            opponentTeamName,
            battle.IsHighlighted);
    }
}
//Where üç kapı.InitiatorUserId sensen başlattığın dövüş.OpponentUserId sensen rakip olduğun dövüş.IsHighlighted true ise taraf olmasan da okunur.
//Highlights sayfası bunu kullanacak. Şu an bayrak hep false. Başkasının dövüş id'si ile GET atarsan battle null olur ve 404 gelir.
//Fighter'lar önce belleğe alınır. Event satırında ad kolonu yok. Ad, Side + SlotIndex ile fighter listesinden bulunur. OrderBy 
//TurnNumber sonra Sequence oynatma sırasıdır. Normal, Technique'den önce gelir.
//BattleOutcome domain enum'u (int) ile sayıya, sonra BattleOutcomeDto'ya gider.POST ile aynı cast.
//    JSON'da outcome yine 0 / 1 / 2 olur. Liste GET'teki "OpponentWin" string'i BattleSummaryDto içindi. Detay DTO'su enum taşır.