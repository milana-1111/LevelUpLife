using System.Globalization;
using LevelUpLife.Core.Contracts;
using LevelUpLife.Core.Services;
using LevelUpLife.Core.Validation;

namespace LevelUpLife.Api.Endpoints;

/// <summary>
/// Адреса категорий и привычек. Все они работают с привычками того пользователя,
/// чей токен пришёл в запросе.
/// </summary>
public static class HabitEndpoints
{
    /// <summary>
    /// Подключает адреса категорий и привычек.
    /// </summary>
    /// <param name="app">Приложение, к которому подключаются адреса.</param>
    public static void MapHabitEndpoints(this WebApplication app)
    {
        app.MapGet("/api/categories", (IHabitService habits) =>
            Results.Ok(habits.GetCategories().Select(c => DtoMapper.ToDto(c)).ToList()));

        app.MapGet("/api/habits", (HttpContext context, IHabitService habits, string? date, bool? onlyScheduled) =>
        {
            int userId = TokenAuthMiddleware.GetUserId(context);
            return Results.Ok(habits.GetHabits(userId, ParseDate(date), onlyScheduled ?? true));
        });

        app.MapGet("/api/habits/{id:int}", (int id, HttpContext context, IHabitService habits) =>
        {
            var habit = habits.GetHabit(TokenAuthMiddleware.GetUserId(context), id);
            return habit == null ? Results.NotFound(new ErrorResponse("Привычка не найдена.")) : Results.Ok(DtoMapper.ToDto(habit));
        });

        app.MapPost("/api/habits", (HabitRequest request, HttpContext context, IHabitService habits) =>
        {
            int userId = TokenAuthMiddleware.GetUserId(context);
            ValidationResult result = habits.Add(userId, request.Title, request.CategoryId, request.Difficulty, request.DaysOfWeek);
            return result.IsValid ? Results.NoContent() : Results.BadRequest(new ErrorResponse(result.ErrorsText));
        });

        app.MapPut("/api/habits/{id:int}", (int id, HabitRequest request, HttpContext context, IHabitService habits) =>
        {
            int userId = TokenAuthMiddleware.GetUserId(context);
            ValidationResult result = habits.Update(userId, id, request.Title, request.CategoryId, request.Difficulty, request.DaysOfWeek);
            return result.IsValid ? Results.NoContent() : Results.BadRequest(new ErrorResponse(result.ErrorsText));
        });

        app.MapDelete("/api/habits/{id:int}", (int id, HttpContext context, IHabitService habits) =>
        {
            bool deleted = habits.Delete(TokenAuthMiddleware.GetUserId(context), id);
            return deleted ? Results.NoContent() : Results.NotFound(new ErrorResponse("Привычка не найдена."));
        });

        app.MapPost("/api/habits/{id:int}/complete", (int id, string? date, HttpContext context, IHabitService habits) =>
        {
            CompletionResult result = habits.MarkCompleted(TokenAuthMiddleware.GetUserId(context), id, ParseDate(date));
            return ToHttpResult(result);
        });

        app.MapPost("/api/habits/{id:int}/skip", (int id, string? date, HttpContext context, IHabitService habits) =>
        {
            CompletionResult result = habits.MarkSkipped(TokenAuthMiddleware.GetUserId(context), id, ParseDate(date));
            return ToHttpResult(result);
        });
    }

    /// <summary>
    /// Разбирает дату вида «2026-11-16». Если дата не передана или записана неверно, берёт сегодняшнюю.
    /// </summary>
    /// <param name="text">Дата в виде строки.</param>
    /// <returns>Дата без времени.</returns>
    private static DateTime ParseDate(string? text)
    {
        bool parsed = DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date);
        return parsed ? date.Date : DateTime.Today;
    }

    /// <summary>
    /// Превращает результат отметки привычки в ответ сервера.
    /// </summary>
    /// <param name="result">Результат отметки.</param>
    /// <returns>Ответ 200 с данными об опыте или 400 с текстом ошибки.</returns>
    private static IResult ToHttpResult(CompletionResult result)
    {
        return result.IsSuccess
            ? Results.Ok(DtoMapper.ToDto(result))
            : Results.BadRequest(new ErrorResponse(result.ErrorMessage));
    }
}
