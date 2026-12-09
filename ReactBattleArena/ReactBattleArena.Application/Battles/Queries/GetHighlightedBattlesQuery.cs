using MediatR;

namespace ReactBattleArena.Application.Battles.Queries;

public sealed record GetHighlightedBattlesQuery(int Page, int PageSize)
    : IRequest<IReadOnlyList<BattleSummaryDto>>;
// BattleSummaryDto zaten GetMyBattlesQuery.cs içindedir. Aynı isim ikinci kez yazılmaz. UserId yoktur. Liste sahibi JWT’ye bağlı değildir.