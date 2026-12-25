using MediatR;
using Microsoft.EntityFrameworkCore;
using ReactBattleArena.Application.Abstractions;

namespace ReactBattleArena.Application.Characters.Queries;

public sealed class GetCharacterByIdQueryHandler
    : IRequestHandler<GetCharacterByIdQuery, CharacterDetailDto?>
{
    private readonly IApplicationDbContext _db;

    public GetCharacterByIdQueryHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<CharacterDetailDto?> Handle(
        GetCharacterByIdQuery request,
        CancellationToken cancellationToken)
    {
        return await _db.Characters
            .AsNoTracking()
            .Where(c => c.Id == request.Id)
            .Select(c => new CharacterDetailDto(
                c.Id,
                c.Name,
                c.Universe,
                c.Biography,
                c.Rarity,
                c.BaseAttack,
                c.BaseDefense,
                c.BaseHealth,
                c.BaseTechnique,
                c.BaseAccuracy,
                c.BaseForesight,
                c.BaseSpeed,
                c.ImageUrl,
                 c.CountryCode,
                c.Latitude, // Sıra DTO’daki sıra ile aynı olmalı. Record eşlemesi isimle değil, pozisyonla yapılır. Latitude ile Longitude yer değiştirirse harita noktası denize düşer.
                c.Longitude,
                c.CreatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);
    }
}