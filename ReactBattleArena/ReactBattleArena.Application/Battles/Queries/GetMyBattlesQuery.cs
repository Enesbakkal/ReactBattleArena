using MediatR;
using ReactBattleArena.Domain.Battles;
using System.Net.ServerSentEvents;
using static System.Net.WebRequestMethods;

namespace ReactBattleArena.Application.Battles.Queries;

public sealed record GetMyBattlesQuery(Guid UserId, int Page, int PageSize)
    : IRequest<IReadOnlyList<BattleSummaryDto>>;

public sealed record BattleSummaryDto(
    Guid Id,
    string Outcome,
    int TurnCount,
    bool IsSystemOpponent,
    bool IsHighlighted,
    DateTime CreatedAtUtc,
    string InitiatorUserName,
    string OpponentUserName,
    string InitiatorTeamName,
    string OpponentTeamName);

//BattleSummaryDto tek dövüşün kartıdır.fighters ve events burada yok. Geçmiş grid’i önce özeti çizer. Karta basınca sonraki GET /api/battles/{ id}
//olay listesini getirir.Outcome string olur("InitiatorWin", "OpponentWin", "Draw"). Domain enum’u JSON’da sayı olarak da gidebilir; listeyi okurken kelime daha net.
//IsSystemOpponent sistem dizilimine karşı puan yazılmadığını kartta gösterir.IsHighlighted highlights sayfası için aynı satırda durur; bu query onu filtrelemez, sadece taşır.
//GetCharactersQuery PagedCharacterRowsResult ile TotalCount da döner.Burada şimdilik yalnız dilim listesi. Sayfa sonu FE’de “gelen satır sayısı pageSize’dan az” ile anlaşılır. 
//TotalCount istersen sonra ekleriz.