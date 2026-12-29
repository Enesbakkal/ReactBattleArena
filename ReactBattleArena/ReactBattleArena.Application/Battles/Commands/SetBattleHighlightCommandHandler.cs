using MediatR;
using Microsoft.EntityFrameworkCore;
using ReactBattleArena.Application.Abstractions;

namespace ReactBattleArena.Application.Battles.Commands;

public sealed class SetBattleHighlightCommandHandler
    : IRequestHandler<SetBattleHighlightCommand, bool>
{
    private readonly IApplicationDbContext _db;

    public SetBattleHighlightCommandHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<bool> Handle(
        SetBattleHighlightCommand request,
        CancellationToken cancellationToken)
    {
        var battle = await _db.Battles
            .FirstOrDefaultAsync(b => b.Id == request.BattleId, cancellationToken);

        if (battle is null)
            return false;

        battle.SetHighlighted(request.IsHighlighted);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}