using MediatR;

namespace ReactBattleArena.Application.Dashboard.Queries;

public sealed record GetDashboardLeadersQuery
    : IRequest<DashboardLeadersDto>;

public sealed record DashboardLeadersDto(
    IReadOnlyList<DashboardLeaderDto> Damage,
    IReadOnlyList<DashboardLeaderDto> Kills);

public sealed record DashboardLeaderDto(
    Guid CharacterId,
    string Name,
    int Value);