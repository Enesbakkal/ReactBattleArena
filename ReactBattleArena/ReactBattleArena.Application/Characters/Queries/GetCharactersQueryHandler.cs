using MediatR;
using Microsoft.EntityFrameworkCore;
using ReactBattleArena.Application.Abstractions;

namespace ReactBattleArena.Application.Characters.Queries;

public sealed class GetCharactersQueryHandler
    : IRequestHandler<GetCharactersQuery, PagedCharacterRowsResult>
{
    private readonly IApplicationDbContext _db;

    public GetCharactersQueryHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<PagedCharacterRowsResult> Handle(
        GetCharactersQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 200);

        IQueryable<Domain.Characters.Character> query = _db.Characters
            .AsNoTracking()
            .OrderByDescending(c => c.CreatedAtUtc);

        var term = request.Search?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            query = query.Where(c =>
                c.Name.Contains(term) ||
                c.Universe.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CharacterRowDto(
                c.Id,
                c.Name,
                c.Universe,
                c.Rarity,
                c.BaseAttack,
                c.BaseDefense,
                c.BaseSpeed,
                c.BaseHealth,
                c.BaseTechnique,
                c.BaseAccuracy,
                c.BaseForesight,
                c.ImageUrl,
                c.CountryCode,
                c.Latitude, // GET /api/characters?page=1&pageSize=20 bu handler’ı çalıştırır. React liste tipi fazla alanı yok sayar; kart kırılmaz.
                c.Longitude,
                c.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedCharacterRowsResult(items, total);
    }
}