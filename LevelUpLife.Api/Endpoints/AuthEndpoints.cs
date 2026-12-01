using LevelUpLife.Core.Contracts;
using LevelUpLife.Core.Services;

namespace LevelUpLife.Api.Endpoints;

/// <summary>
/// Адреса регистрации, входа, выхода и данных текущего пользователя.
/// </summary>
public static class AuthEndpoints
{
    /// <summary>
    /// Подключает адреса авторизации.
    /// </summary>
    /// <param name="app">Приложение, к которому подключаются адреса.</param>
    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/api/auth/register", (RegisterRequest request, IAuthService auth) =>
        {
            AuthResult result = auth.Register(request.Username, request.Password, request.DisplayName);
            return result.IsSuccess
                ? Results.Ok(ToResponse(result))
                : Results.BadRequest(new ErrorResponse(result.ErrorMessage));
        });

        app.MapPost("/api/auth/login", (LoginRequest request, IAuthService auth) =>
        {
            AuthResult result = auth.Login(request.Username, request.Password);
            return result.IsSuccess
                ? Results.Ok(ToResponse(result))
                : Results.Json(new ErrorResponse(result.ErrorMessage), statusCode: StatusCodes.Status401Unauthorized);
        });

        app.MapPost("/api/auth/logout", (HttpContext context, ITokenAuthenticator tokens) =>
        {
            string? token = TokenAuthMiddleware.GetToken(context);
            if (token != null)
            {
                tokens.Revoke(token);
            }

            return Results.NoContent();
        });

        app.MapGet("/api/users/me", (HttpContext context, IAuthService auth) =>
        {
            var user = auth.GetUser(TokenAuthMiddleware.GetUserId(context));
            return user == null ? Results.NotFound(new ErrorResponse("Пользователь не найден.")) : Results.Ok(DtoMapper.ToDto(user));
        });
    }

    /// <summary>
    /// Собирает ответ сервера на успешный вход или регистрацию.
    /// </summary>
    /// <param name="result">Успешный результат авторизации.</param>
    /// <returns>Токен и данные пользователя без хеша пароля.</returns>
    private static AuthResponse ToResponse(AuthResult result)
    {
        return new AuthResponse(result.Token!, DtoMapper.ToDto(result.User!));
    }
}
