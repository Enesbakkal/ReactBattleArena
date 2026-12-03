using MediatR;
using ReactBattleArena.Application.Battles.Commands;

namespace ReactBattleArena.Application.Battles.Queries;

public sealed record GetBattleByIdQuery(Guid BattleId, Guid UserId)
    : IRequest<BattleDetailDto?>;
// Dönüş BattleDetailDto?. Kayıt yoksa veya bu kullanıcı o dövüşün tarafı değilse null.
// Controller null'u 404 yapar. BattleDetailDto Commands klasöründe duruyor. POST ile GET aynı gövdeyi konuşsun diye yeni bir detay tipi açılmadı.