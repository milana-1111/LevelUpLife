namespace LevelUpLife.Client;

/// <summary>
/// Хранит адрес сервера и проверяет связь с ним запросом /api/health.
/// </summary>
public class ServerConnection : IServerConnection
{
    private readonly ApiSettings _settings;
    private readonly ApiClient _api;

    /// <summary>
    /// Создаёт объект подключения.
    /// </summary>
    /// <param name="settings">Настройки с адресом сервера.</param>
    /// <param name="api">Клиент для запросов к серверу.</param>
    public ServerConnection(ApiSettings settings, ApiClient api)
    {
        _settings = settings;
        _api = api;
    }

    /// <summary>Текущий адрес сервера.</summary>
    public string ServerUrl => _settings.ApiUrl;

    /// <summary>
    /// Проверяет введённый адрес, приводит его к полному виду и сохраняет в настройках.
    /// </summary>
    /// <param name="input">Адрес, который ввёл пользователь.</param>
    /// <param name="error">Текст ошибки, если адрес неверный.</param>
    /// <returns><c>true</c>, если адрес принят.</returns>
    public bool TrySetUrl(string? input, out string error)
    {
        string? normalized = ApiSettings.Normalize(input);
        if (normalized == null)
        {
            error = "Введите адрес сервера, например 192.168.0.10 или http://192.168.0.10:5080.";
            return false;
        }

        _settings.ApiUrl = normalized;
        _settings.Save();
        error = string.Empty;
        return true;
    }

    /// <summary>
    /// Проверяет, отвечает ли сервер по текущему адресу.
    /// </summary>
    /// <param name="message">Результат проверки словами.</param>
    /// <returns><c>true</c>, если сервер доступен.</returns>
    public bool Check(out string message)
    {
        try
        {
            ApiResult<object> result = _api.Send<object>(HttpMethod.Get, "api/health", requireAuth: false);
            message = result.IsSuccess ? "Сервер доступен." : "Сервер ответил с ошибкой.";
            return result.IsSuccess;
        }
        catch (ApiException ex)
        {
            message = ex.Message;
            return false;
        }
    }
}
