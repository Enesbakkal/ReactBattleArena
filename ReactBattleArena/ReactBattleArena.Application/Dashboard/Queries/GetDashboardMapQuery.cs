using MediatR;

namespace ReactBattleArena.Application.Dashboard.Queries;

public sealed record GetDashboardMapQuery
    : IRequest<IReadOnlyList<DashboardMapPinDto>>;

public sealed record DashboardMapPinDto(
    Guid Id,
    string Name,
    string CountryCode,
    decimal Latitude,
    decimal Longitude);
// Bu query’nin UserId alanı yok. Katalog herkese açık; harita pin’i de katalog satırıdır. CountryCode burada string, string? değil: handler yalnız dolu satırları seçecek.