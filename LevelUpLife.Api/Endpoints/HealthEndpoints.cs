namespace LevelUpLife.Api.Endpoints;

/// <summary>
/// Проверка того, что сервер работает.
/// </summary>
public static class HealthEndpoints
{
    /// <summary>
    /// Подключает адрес GET /api/health.
    /// </summary>
    /// <param name="app">Приложение, к которому подключаются адреса.</param>
    public static void MapHealthEndpoints(this WebApplication app)
    {
        app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
    }
}
