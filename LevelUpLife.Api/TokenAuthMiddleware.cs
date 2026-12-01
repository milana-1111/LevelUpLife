using LevelUpLife.Core.Contracts;
using LevelUpLife.Core.Services;

namespace LevelUpLife.Api;

/// <summary>
/// Проверяет токен сессии у всех запросов к /api/, кроме входа, регистрации и проверки связи.
/// Токен передаётся в заголовке «Authorization: Bearer токен».
/// </summary>
public class TokenAuthMiddleware
{
    private const string UserIdKey = "UserId";

    private static readonly string[] PublicPaths =
    {
        "/api/health",
        "/api/auth/login",
        "/api/auth/register"
    };

    private readonly RequestDelegate _next;

    /// <summary>
    /// Создаёт обработчик.
    /// </summary>
    /// <param name="next">Следующий обработчик в цепочке.</param>
    public TokenAuthMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    /// <summary>
    /// Проверяет токен. Если он верный, запоминает идентификатор пользователя и пропускает запрос дальше.
    /// Иначе отвечает кодом 401.
    /// </summary>
    /// <param name="context">Контекст запроса.</param>
    /// <param name="authenticator">Проверка токенов.</param>
    /// <returns>Задача, завершающаяся после обработки запроса.</returns>
    public async Task InvokeAsync(HttpContext context, ITokenAuthenticator authenticator)
    {
        string path = context.Request.Path.Value ?? string.Empty;
        bool isPublic = !path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase)
                        || PublicPaths.Contains(path.TrimEnd('/'), StringComparer.OrdinalIgnoreCase);
        if (isPublic)
        {
            await _next(context);
            return;
        }

        string? token = GetToken(context);
        AuthResult result = token == null ? AuthResult.Fail("Требуется вход в систему.") : authenticator.Authenticate(token);
        if (!result.IsSuccess)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new ErrorResponse("Требуется вход в систему."));
            return;
        }

        context.Items[UserIdKey] = result.User!.Id;
        await _next(context);
    }

    /// <summary>
    /// Достаёт токен из заголовка Authorization.
    /// </summary>
    /// <param name="context">Контекст запроса.</param>
    /// <returns>Токен или <c>null</c>, если заголовка нет или он неверного вида.</returns>
    public static string? GetToken(HttpContext context)
    {
        string header = context.Request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        if (header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            string token = header[prefix.Length..].Trim();
            return token.Length > 0 ? token : null;
        }

        return null;
    }

    /// <summary>
    /// Возвращает идентификатор пользователя, которого определила проверка токена.
    /// </summary>
    /// <param name="context">Контекст запроса.</param>
    /// <returns>Идентификатор пользователя.</returns>
    public static int GetUserId(HttpContext context)
    {
        return (int)context.Items[UserIdKey]!;
    }
}
