using System.Net;

namespace LevelUpLife.Client;

/// <summary>
/// Результат запроса к серверу: успех с данными или ошибка с текстом.
/// </summary>
/// <typeparam name="T">Тип данных в успешном ответе.</typeparam>
public class ApiResult<T>
{
    /// <summary>Признак успешного ответа (код 2xx).</summary>
    public bool IsSuccess { get; private set; }

    /// <summary>Код ответа сервера.</summary>
    public HttpStatusCode StatusCode { get; private set; }

    /// <summary>Данные из ответа (если они были).</summary>
    public T? Data { get; private set; }

    /// <summary>Текст ошибки для пользователя (при неудаче).</summary>
    public string Error { get; private set; } = string.Empty;

    /// <summary>
    /// Создаёт успешный результат.
    /// </summary>
    /// <param name="statusCode">Код ответа.</param>
    /// <param name="data">Данные из ответа.</param>
    /// <returns>Успешный результат.</returns>
    public static ApiResult<T> Ok(HttpStatusCode statusCode, T? data)
    {
        return new ApiResult<T> { IsSuccess = true, StatusCode = statusCode, Data = data };
    }

    /// <summary>
    /// Создаёт результат с ошибкой.
    /// </summary>
    /// <param name="statusCode">Код ответа.</param>
    /// <param name="error">Текст ошибки.</param>
    /// <returns>Результат с ошибкой.</returns>
    public static ApiResult<T> Fail(HttpStatusCode statusCode, string error)
    {
        return new ApiResult<T> { IsSuccess = false, StatusCode = statusCode, Error = error };
    }
}
