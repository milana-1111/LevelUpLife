using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using LevelUpLife.Core.Contracts;
using LevelUpLife.Core.Services;

namespace LevelUpLife.Client;

/// <summary>
/// Отправляет запросы на сервер и разбирает ответы. Подставляет токен сессии в заголовок.
/// Запросы синхронные, чтобы работать с теми же интерфейсами, что и локальные сервисы.
/// </summary>
public class ApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly ISessionStore _tokenStore;
    private readonly ApiSettings? _settings;

    /// <summary>
    /// Создаёт клиент.
    /// </summary>
    /// <param name="http">HTTP-клиент с ограничением времени ожидания.</param>
    /// <param name="tokenStore">Хранилище токена сессии на компьютере пользователя.</param>
    /// <param name="settings">
    /// Настройки с адресом сервера. Если заданы, адрес берётся из них при каждом запросе,
    /// поэтому его можно менять, не перезапуская приложение. Если не заданы, адрес берётся у HttpClient.
    /// </param>
    public ApiClient(HttpClient http, ISessionStore tokenStore, ApiSettings? settings = null)
    {
        _http = http;
        _tokenStore = tokenStore;
        _settings = settings;
    }

    /// <summary>
    /// Отправляет запрос и разбирает ответ.
    /// </summary>
    /// <typeparam name="T">Тип данных, которые ожидаются в ответе.</typeparam>
    /// <param name="method">HTTP-метод (GET, POST, PUT, DELETE).</param>
    /// <param name="url">Адрес относительно адреса сервера, например «api/habits».</param>
    /// <param name="body">Тело запроса (будет передано как JSON) или <c>null</c>.</param>
    /// <param name="requireAuth">Добавлять ли токен сессии в заголовок.</param>
    /// <returns>Результат запроса: данные или текст ошибки.</returns>
    /// <exception cref="ApiException">Если сервер недоступен, не ответил вовремя или прислал непонятный ответ.</exception>
    public ApiResult<T> Send<T>(HttpMethod method, string url, object? body = null, bool requireAuth = true)
    {
        Uri requestUri = _settings != null
            ? new Uri(_settings.GetBaseAddress(), url)
            : new Uri(url, UriKind.RelativeOrAbsolute);

        using var request = new HttpRequestMessage(method, requestUri);

        if (requireAuth)
        {
            string? token = _tokenStore.Load();
            if (token != null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        if (body != null)
        {
            request.Content = new StringContent(JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json");
        }

        try
        {
            using HttpResponseMessage response = _http.Send(request);
            string text = ReadBody(response);

            if (!response.IsSuccessStatusCode)
            {
                return ApiResult<T>.Fail(response.StatusCode, ExtractError(text, response.StatusCode));
            }

            T? data = string.IsNullOrWhiteSpace(text) ? default : JsonSerializer.Deserialize<T>(text, JsonOptions);
            return ApiResult<T>.Ok(response.StatusCode, data);
        }
        catch (HttpRequestException ex)
        {
            throw new ApiException("Не удалось связаться с сервером. Проверьте подключение и адрес сервера.", ex);
        }
        catch (TaskCanceledException ex)
        {
            throw new ApiException("Сервер не ответил вовремя. Попробуйте ещё раз.", ex);
        }
        catch (JsonException ex)
        {
            throw new ApiException("Сервер прислал непонятный ответ.", ex);
        }
    }

    /// <summary>
    /// Читает тело ответа как текст.
    /// </summary>
    /// <param name="response">Ответ сервера.</param>
    /// <returns>Текст ответа (может быть пустым).</returns>
    private static string ReadBody(HttpResponseMessage response)
    {
        using var reader = new StreamReader(response.Content.ReadAsStream(), Encoding.UTF8);
        return reader.ReadToEnd();
    }

    /// <summary>
    /// Достаёт текст ошибки из ответа сервера. Если его нет, подбирает понятное сообщение по коду.
    /// </summary>
    /// <param name="text">Тело ответа.</param>
    /// <param name="statusCode">Код ответа.</param>
    /// <returns>Текст ошибки для пользователя.</returns>
    private static string ExtractError(string text, HttpStatusCode statusCode)
    {
        try
        {
            ErrorResponse? error = string.IsNullOrWhiteSpace(text) ? null : JsonSerializer.Deserialize<ErrorResponse>(text, JsonOptions);
            if (!string.IsNullOrWhiteSpace(error?.Error))
            {
                return error.Error;
            }
        }
        catch (JsonException)
        {
            // Тело ответа не похоже на сообщение об ошибке: используем сообщение по коду.
        }

        return statusCode switch
        {
            HttpStatusCode.Unauthorized => "Требуется вход в систему.",
            HttpStatusCode.NotFound => "Не найдено.",
            _ => $"Ошибка сервера (код {(int)statusCode})."
        };
    }
}
