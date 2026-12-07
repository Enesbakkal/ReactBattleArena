using MediatR;
using Microsoft.EntityFrameworkCore;
using ReactBattleArena.Application.Abstractions;

namespace ReactBattleArena.Application.Teams.Commands;

public sealed class RemoveTeamMemberCommandHandler
    : IRequestHandler<RemoveTeamMemberCommand, bool>
{
    private readonly IApplicationDbContext _db;

    public RemoveTeamMemberCommandHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<bool> Handle(
        RemoveTeamMemberCommand request,
        CancellationToken cancellationToken)
    {
        var team = await _db.Teams.FirstOrDefaultAsync(
    t => t.Id == request.TeamId && t.OwnerUserId == request.OwnerUserId,
    cancellationToken);

        if (team is null)
            return false;

        var member = await _db.TeamMembers.FirstOrDefaultAsync(
            m => m.TeamId == request.TeamId && m.SlotIndex == request.SlotIndex,
            cancellationToken);

        if (member is null)
            return false;

        var character = await _db.Characters.FirstAsync(
            c => c.Id == member.CharacterId,
            cancellationToken);

        var power = character.BaseHealth + character.BaseAttack + character.BaseTechnique;
        _db.TeamMembers.Remove(member);
        team.RemoveMemberPower(power);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
    //  Üyelik satırını siler. Slot boşsa veya takım senin değilse false → controller 404. Karakter id’sine gerek yok; UI hangi kutuya bastığını slotIndex ile bilir.
}