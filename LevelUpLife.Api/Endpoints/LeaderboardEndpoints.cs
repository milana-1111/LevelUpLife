using LevelUpLife.Core.Contracts;
using LevelUpLife.Core.Services;

namespace LevelUpLife.Api.Endpoints;

/// <summary>
/// Адреса таблицы лидеров.
/// </summary>
public static class LeaderboardEndpoints
{
    private const int DefaultCount = 20;
    private const int MaxCount = 100;

    /// <summary>
    /// Подключает адреса рейтинга.
    /// </summary>
    /// <param name="app">Приложение, к которому подключаются адреса.</param>
    public static void MapLeaderboardEndpoints(this WebApplication app)
    {
        app.MapGet("/api/leaderboard", (ILeaderboardService leaderboard, int? count) =>
        {
            int limit = Math.Clamp(count ?? DefaultCount, 1, MaxCount);
            return Results.Ok(leaderboard.GetTop(limit));
        });

        app.MapGet("/api/leaderboard/rank", (HttpContext context, ILeaderboardService leaderboard) =>
        {
            int rank = leaderboard.GetRank(TokenAuthMiddleware.GetUserId(context));
            return Results.Ok(new RankDto(rank));
        });
    }
}
