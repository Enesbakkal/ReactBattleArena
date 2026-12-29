using MediatR;

namespace ReactBattleArena.Application.Dashboard.Queries;

public sealed record GetDashboardOverviewQuery(Guid UserId)
    : IRequest<DashboardOverviewDto>;

public sealed record DashboardOverviewDto(
    IReadOnlyList<DashboardUniverseDto> Universes,
    IReadOnlyList<DashboardRecentBattleDto> RecentBattles,
    IReadOnlyList<DashboardTopTeamDto> TopTeams,
    IReadOnlyList<DashboardOutcomeDto> Outcomes,
    IReadOnlyList<DashboardRarityDto> Rarities,
    DashboardScoreDto Score);

public sealed record DashboardScoreDto(
    int Points,
    int Wins,
    int Losses,
    int Draws);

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

public sealed record DashboardOutcomeDto(
    string Outcome,
    int Count);

public sealed record DashboardRarityDto(
    int Rarity,
    int Count);