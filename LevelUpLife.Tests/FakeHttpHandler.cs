using System.Net;
using System.Text;

namespace LevelUpLife.Tests;

/// <summary>
/// Подставной HTTP-обработчик для тестов: вместо настоящего сервера возвращает заранее заданный ответ
/// и запоминает отправленный запрос.
/// </summary>
public class FakeHttpHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

    /// <summary>Последний полученный запрос.</summary>
    public HttpRequestMessage? LastRequest { get; private set; }

    /// <summary>Тело последнего запроса в виде текста.</summary>
    public string LastBody { get; private set; } = string.Empty;

    /// <summary>
    /// Создаёт обработчик.
    /// </summary>
    /// <param name="respond">Функция, которая по запросу возвращает ответ (или выбрасывает исключение).</param>
    public FakeHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        _respond = respond;
    }

    /// <summary>
    /// Создаёт ответ с JSON.
    /// </summary>
    /// <param name="status">Код ответа.</param>
    /// <param name="json">Тело ответа в виде JSON.</param>
    /// <returns>Готовый ответ.</returns>
    public static HttpResponseMessage Json(HttpStatusCode status, string json)
    {
        return new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
    }

    /// <summary>
    /// Синхронная обработка запроса (её вызывает HttpClient.Send).
    /// </summary>
    /// <param name="request">Запрос.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Ответ.</returns>
    protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequest = request;
        LastBody = request.Content?.ReadAsStringAsync().GetAwaiter().GetResult() ?? string.Empty;
        return _respond(request);
    }

    /// <summary>
    /// Асинхронная обработка запроса.
    /// </summary>
    /// <param name="request">Запрос.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Задача с ответом.</returns>
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        return Task.FromResult(Send(request, cancellationToken));
    }
}
