using MediatR;
using Microsoft.EntityFrameworkCore;
using ReactBattleArena.Application.Abstractions;

namespace ReactBattleArena.Application.Dashboard.Queries;

public sealed class GetDashboardMapQueryHandler
    : IRequestHandler<GetDashboardMapQuery, IReadOnlyList<DashboardMapPinDto>>
{
    private readonly IApplicationDbContext _db;

    public GetDashboardMapQueryHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<DashboardMapPinDto>> Handle(
        GetDashboardMapQuery request,
        CancellationToken cancellationToken)
    {
        return await _db.Characters
            .AsNoTracking()
            .Where(c =>
                c.CountryCode != null
                && c.Latitude != null
                && c.Longitude != null)
            .OrderBy(c => c.Name)
            .Select(c => new DashboardMapPinDto(
                c.Id,
                c.Name,
                c.CountryCode!,
                c.Latitude!.Value,
                c.Longitude!.Value))
            .ToListAsync(cancellationToken);
        // Where boş koordinatlı karakteri dışarıda bırakır; haritada görünmeme kuralı burada uygulanır. ! ve .Value, süzgeçten sonra alanın dolu olduğunu derleyiciye söyler.
    }
}