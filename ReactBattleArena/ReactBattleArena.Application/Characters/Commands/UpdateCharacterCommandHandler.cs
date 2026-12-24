using MediatR;
using Microsoft.EntityFrameworkCore;
using ReactBattleArena.Application.Abstractions;

namespace ReactBattleArena.Application.Characters.Commands;

public sealed class UpdateCharacterCommandHandler : IRequestHandler<UpdateCharacterCommand, bool>
{
    private readonly IApplicationDbContext _db;

    public UpdateCharacterCommandHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<bool> Handle(UpdateCharacterCommand request, CancellationToken cancellationToken)
    {
        var entity = await _db.Characters
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (entity is null)
            return false; // controller 404 yazar

        var oldPower = entity.BaseHealth + entity.BaseAttack + entity.BaseTechnique;

        entity.Update(
            request.Name,
            request.Universe,
            request.Biography,
            request.Rarity,
            request.BaseAttack,
            request.BaseDefense,
            request.BaseSpeed,
            request.BaseHealth,
            request.BaseTechnique,
            request.BaseAccuracy,
            request.BaseForesight,
            request.ImageUrl,
            request.CountryCode,
            request.Latitude,
            request.Longitude);

        var newPower = entity.BaseHealth + entity.BaseAttack + entity.BaseTechnique;
        var delta = newPower - oldPower;

        if (delta != 0)
        {
            // oldPower, Update çağrılmadan okunur. Update karakterin üstündeki sayıları değiştirir.
            // delta 0 ise isim, savunma veya hız değişmiştir. Takım sorgusu atılmaz. delta 0 değilse bu karakterin üye olduğu her takımın PowerSum değeri aynı fark kadar kayar.
            // Bir karakter bir takımda tek satırdır. SaveChangesAsync karakteri ve takım satırlarını birlikte yazar.
            var teamIds = await _db.TeamMembers
                .Where(m => m.CharacterId == entity.Id)
                .Select(m => m.TeamId)
                .ToListAsync(cancellationToken);

            var teams = await _db.Teams
                .Where(t => teamIds.Contains(t.Id))
                .ToListAsync(cancellationToken);

            foreach (var team in teams)
                team.AdjustPowerSum(delta);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}