using MediatR;

namespace ReactBattleArena.Application.Battles.Commands;

public sealed record SetBattleHighlightCommand(Guid BattleId, bool IsHighlighted)
    : IRequest<bool>;