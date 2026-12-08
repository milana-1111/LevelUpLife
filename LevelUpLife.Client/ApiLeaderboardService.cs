using LevelUpLife.Core.Contracts;
using LevelUpLife.Core.Services;

namespace LevelUpLife.Client;

/// <summary>
/// Таблица лидеров через сервер: один рейтинг для игроков на всех компьютерах.
/// </summary>
public class ApiLeaderboardService : ILeaderboardService
{
    private readonly ApiClient _api;

    /// <summary>
    /// Создаёт сервис рейтинга.
    /// </summary>
    /// <param name="api">Клиент для запросов к серверу.</param>
    public ApiLeaderboardService(ApiClient api)
    {
        _api = api;
    }

    /// <summary>
    /// Загружает лучших игроков.
    /// </summary>
    /// <param name="count">Сколько игроков вернуть.</param>
    /// <returns>Список по убыванию опыта.</returns>
    /// <exception cref="ApiException">Если сервер недоступен.</exception>
    public List<LeaderboardEntry> GetTop(int count)
    {
        ApiResult<List<LeaderboardEntry>> result = _api.Send<List<LeaderboardEntry>>(
            HttpMethod.Get, $"api/leaderboard?count={count}");
        return result.IsSuccess && result.Data != null ? result.Data : new List<LeaderboardEntry>();
    }

    /// <summary>
    /// Загружает место текущего пользователя в рейтинге.
    /// </summary>
    /// <param name="userId">Идентификатор пользователя (сервер определяет его по токену).</param>
    /// <returns>Место в рейтинге или 0, если его не удалось получить.</returns>
    /// <exception cref="ApiException">Если сервер недоступен.</exception>
    public int GetRank(int userId)
    {
        ApiResult<RankDto> result = _api.Send<RankDto>(HttpMethod.Get, "api/leaderboard/rank");
        return result.IsSuccess && result.Data != null ? result.Data.Rank : 0;
    }
}
