using MediatR;

namespace ReactBattleArena.Application.Dashboard.Queries;

public sealed record GetDashboardOverviewQuery
    : IRequest<DashboardOverviewDto>;

public sealed record DashboardOverviewDto(
    IReadOnlyList<DashboardUniverseDto> Universes,
    IReadOnlyList<DashboardRecentBattleDto> RecentBattles,
    IReadOnlyList<DashboardTopTeamDto> TopTeams);

public sealed record DashboardUniverseDto(
    string Universe,
    int Count);

public sealed record DashboardRecentBattleDto(
    Guid Id,
    string InitiatorUserName,
    string OpponentUserName,
    string WinnerUserName,
    string Outcome,
    DateTime CreatedAtUtc);

public sealed record DashboardTopTeamDto(
    Guid Id,
    string Name,
    string OwnerUserName,
    int PowerSum);