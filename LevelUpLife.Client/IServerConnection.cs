namespace LevelUpLife.Client;

/// <summary>
/// Адрес сервера и проверка связи с ним. Нужна окну входа, чтобы пользователь мог
/// ввести IP-адрес сервера прямо в приложении.
/// </summary>
public interface IServerConnection
{
    /// <summary>Текущий адрес сервера.</summary>
    string ServerUrl { get; }

    /// <summary>
    /// Проверяет введённый адрес, приводит его к полному виду и запоминает.
    /// </summary>
    /// <param name="input">Адрес, который ввёл пользователь (например, «192.168.0.10»).</param>
    /// <param name="error">Текст ошибки, если адрес неверный.</param>
    /// <returns><c>true</c>, если адрес принят.</returns>
    bool TrySetUrl(string? input, out string error);

    /// <summary>
    /// Проверяет, отвечает ли сервер по текущему адресу.
    /// </summary>
    /// <param name="message">Результат проверки словами.</param>
    /// <returns><c>true</c>, если сервер доступен.</returns>
    bool Check(out string message);
}
