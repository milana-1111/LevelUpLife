using System.Globalization;
using LevelUpLife.Core.Contracts;
using LevelUpLife.Core.Enums;
using LevelUpLife.Core.Models;
using LevelUpLife.Core.Services;
using LevelUpLife.Core.Validation;

namespace LevelUpLife.Client;

/// <summary>
/// Работа с привычками через сервер. Сервер сам определяет пользователя по токену,
/// поэтому параметр идентификатора пользователя здесь не передаётся.
/// </summary>
public class ApiHabitService : IHabitService
{
    private readonly ApiClient _api;

    /// <summary>
    /// Создаёт сервис привычек.
    /// </summary>
    /// <param name="api">Клиент для запросов к серверу.</param>
    public ApiHabitService(ApiClient api)
    {
        _api = api;
    }

    /// <summary>
    /// Загружает категории.
    /// </summary>
    /// <returns>Список категорий.</returns>
    /// <exception cref="ApiException">Если сервер недоступен.</exception>
    public List<Category> GetCategories()
    {
        ApiResult<List<CategoryDto>> result = _api.Send<List<CategoryDto>>(HttpMethod.Get, "api/categories");
        return result.IsSuccess && result.Data != null
            ? result.Data.Select(DtoMapper.ToCategory).ToList()
            : new List<Category>();
    }

    /// <summary>
    /// Загружает привычку.
    /// </summary>
    /// <param name="userId">Идентификатор владельца (сервер определяет его по токену).</param>
    /// <param name="habitId">Идентификатор привычки.</param>
    /// <returns>Привычка или <c>null</c>, если не найдена.</returns>
    /// <exception cref="ApiException">Если сервер недоступен.</exception>
    public Habit? GetHabit(int userId, int habitId)
    {
        ApiResult<HabitDto> result = _api.Send<HabitDto>(HttpMethod.Get, $"api/habits/{habitId}");
        return result.IsSuccess && result.Data != null ? DtoMapper.ToHabit(result.Data) : null;
    }

    /// <summary>
    /// Загружает привычки со статусом за указанный день.
    /// </summary>
    /// <param name="userId">Идентификатор владельца (сервер определяет его по токену).</param>
    /// <param name="date">День, за который нужен статус.</param>
    /// <param name="onlyScheduled">Только привычки, запланированные на этот день недели.</param>
    /// <returns>Список привычек со статусами.</returns>
    /// <exception cref="ApiException">Если сервер недоступен.</exception>
    public List<TodayHabit> GetHabits(int userId, DateTime date, bool onlyScheduled)
    {
        string day = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string flag = onlyScheduled ? "true" : "false";

        ApiResult<List<TodayHabit>> result = _api.Send<List<TodayHabit>>(
            HttpMethod.Get, $"api/habits?date={day}&onlyScheduled={flag}");
        return result.IsSuccess && result.Data != null ? result.Data : new List<TodayHabit>();
    }

    /// <summary>
    /// Создаёт привычку на сервере.
    /// </summary>
    /// <param name="userId">Идентификатор владельца (сервер определяет его по токену).</param>
    /// <param name="title">Название.</param>
    /// <param name="categoryId">Идентификатор категории.</param>
    /// <param name="difficulty">Сложность.</param>
    /// <param name="daysOfWeek">Маска дней недели.</param>
    /// <returns>Результат проверки: ошибки или успех.</returns>
    /// <exception cref="ApiException">Если сервер недоступен.</exception>
    public ValidationResult Add(int userId, string title, int categoryId, Difficulty difficulty, string daysOfWeek)
    {
        var request = new HabitRequest(title, categoryId, difficulty, daysOfWeek);
        ApiResult<object> result = _api.Send<object>(HttpMethod.Post, "api/habits", request);
        return ToValidation(result);
    }

    /// <summary>
    /// Изменяет привычку на сервере.
    /// </summary>
    /// <param name="userId">Идентификатор владельца (сервер определяет его по токену).</param>
    /// <param name="habitId">Идентификатор привычки.</param>
    /// <param name="title">Новое название.</param>
    /// <param name="categoryId">Новая категория.</param>
    /// <param name="difficulty">Новая сложность.</param>
    /// <param name="daysOfWeek">Новая маска дней недели.</param>
    /// <returns>Результат проверки: ошибки или успех.</returns>
    /// <exception cref="ApiException">Если сервер недоступен.</exception>
    public ValidationResult Update(int userId, int habitId, string title, int categoryId, Difficulty difficulty, string daysOfWeek)
    {
        var request = new HabitRequest(title, categoryId, difficulty, daysOfWeek);
        ApiResult<object> result = _api.Send<object>(HttpMethod.Put, $"api/habits/{habitId}", request);
        return ToValidation(result);
    }

    /// <summary>
    /// Удаляет привычку на сервере.
    /// </summary>
    /// <param name="userId">Идентификатор владельца (сервер определяет его по токену).</param>
    /// <param name="habitId">Идентификатор привычки.</param>
    /// <returns><c>true</c>, если привычка была удалена.</returns>
    /// <exception cref="ApiException">Если сервер недоступен.</exception>
    public bool Delete(int userId, int habitId)
    {
        return _api.Send<object>(HttpMethod.Delete, $"api/habits/{habitId}").IsSuccess;
    }

    /// <summary>
    /// Отмечает привычку выполненной на сервере.
    /// </summary>
    /// <param name="userId">Идентификатор владельца (сервер определяет его по токену).</param>
    /// <param name="habitId">Идентификатор привычки.</param>
    /// <param name="date">День отметки.</param>
    /// <returns>Результат: опыт и уровень или ошибка.</returns>
    /// <exception cref="ApiException">Если сервер недоступен.</exception>
    public CompletionResult MarkCompleted(int userId, int habitId, DateTime date)
    {
        return Mark(habitId, "complete", date);
    }

    /// <summary>
    /// Отмечает привычку пропущенной на сервере.
    /// </summary>
    /// <param name="userId">Идентификатор владельца (сервер определяет его по токену).</param>
    /// <param name="habitId">Идентификатор привычки.</param>
    /// <param name="date">День отметки.</param>
    /// <returns>Результат операции.</returns>
    /// <exception cref="ApiException">Если сервер недоступен.</exception>
    public CompletionResult MarkSkipped(int userId, int habitId, DateTime date)
    {
        return Mark(habitId, "skip", date);
    }

    /// <summary>
    /// Отправляет на сервер отметку привычки («выполнена» или «пропущена»).
    /// </summary>
    /// <param name="habitId">Идентификатор привычки.</param>
    /// <param name="action">Действие: «complete» или «skip».</param>
    /// <param name="date">День отметки.</param>
    /// <returns>Результат операции.</returns>
    private CompletionResult Mark(int habitId, string action, DateTime date)
    {
        string day = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        ApiResult<CompletionDto> result = _api.Send<CompletionDto>(
            HttpMethod.Post, $"api/habits/{habitId}/{action}?date={day}");

        if (!result.IsSuccess || result.Data == null)
        {
            return CompletionResult.Fail(string.IsNullOrEmpty(result.Error) ? "Не удалось выполнить операцию." : result.Error);
        }

        return DtoMapper.ToCompletionResult(result.Data);
    }

    /// <summary>
    /// Превращает ответ сервера на создание или изменение привычки в результат проверки.
    /// </summary>
    /// <param name="result">Ответ сервера.</param>
    /// <returns>Успех или ошибка с текстом сервера.</returns>
    private static ValidationResult ToValidation(ApiResult<object> result)
    {
        return result.IsSuccess ? ValidationResult.Success() : ValidationResult.Failure(result.Error);
    }
}
