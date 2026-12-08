using System.Net;
using LevelUpLife.Core.Contracts;
using LevelUpLife.Core.Models;
using LevelUpLife.Core.Services;

namespace LevelUpLife.Client;

/// <summary>
/// Авторизация через сервер. Токен сессии хранится на компьютере пользователя.
/// </summary>
public class ApiAuthService : IAuthService
{
    private readonly ApiClient _api;
    private readonly ISessionStore _tokenStore;

    /// <summary>
    /// Создаёт сервис авторизации.
    /// </summary>
    /// <param name="api">Клиент для запросов к серверу.</param>
    /// <param name="tokenStore">Хранилище токена сессии.</param>
    public ApiAuthService(ApiClient api, ISessionStore tokenStore)
    {
        _api = api;
        _tokenStore = tokenStore;
    }

    /// <summary>
    /// Регистрирует нового пользователя на сервере и сразу входит в систему.
    /// </summary>
    /// <param name="username">Логин.</param>
    /// <param name="password">Пароль.</param>
    /// <param name="displayName">Имя в таблице лидеров.</param>
    /// <returns>Результат операции.</returns>
    public AuthResult Register(string username, string password, string displayName)
    {
        return Authorize("api/auth/register", new RegisterRequest(username, password, displayName));
    }

    /// <summary>
    /// Выполняет вход по логину и паролю.
    /// </summary>
    /// <param name="username">Логин.</param>
    /// <param name="password">Пароль.</param>
    /// <returns>Результат операции.</returns>
    public AuthResult Login(string username, string password)
    {
        return Authorize("api/auth/login", new LoginRequest(username, password));
    }

    /// <summary>
    /// Выходит из аккаунта: сообщает серверу и удаляет токен на этом компьютере.
    /// Если сервер недоступен, токен всё равно удаляется.
    /// </summary>
    public void Logout()
    {
        try
        {
            _api.Send<object>(HttpMethod.Post, "api/auth/logout");
        }
        catch (ApiException)
        {
            // Сервер недоступен: токен будет удалён локально, на сервере он истечёт сам.
        }
        finally
        {
            _tokenStore.Clear();
        }
    }

    /// <summary>
    /// Восстанавливает вход по сохранённому токену. Если сервер недоступен, возвращает ошибку,
    /// но токен не удаляет: при следующем запуске вход может получиться.
    /// </summary>
    /// <returns>Результат операции.</returns>
    public AuthResult RestoreSession()
    {
        string? token = _tokenStore.Load();
        if (token == null)
        {
            return AuthResult.Fail("Сессия не найдена.");
        }

        try
        {
            ApiResult<UserDto> result = _api.Send<UserDto>(HttpMethod.Get, "api/users/me");
            if (result.IsSuccess && result.Data != null)
            {
                return AuthResult.Success(DtoMapper.ToUser(result.Data), token);
            }

            if (result.StatusCode == HttpStatusCode.Unauthorized)
            {
                _tokenStore.Clear();
                return AuthResult.Fail("Сессия недействительна. Войдите заново.");
            }

            return AuthResult.Fail(result.Error);
        }
        catch (ApiException ex)
        {
            return AuthResult.Fail(ex.Message);
        }
    }

    /// <summary>
    /// Загружает с сервера актуальные данные текущего пользователя.
    /// </summary>
    /// <param name="userId">Идентификатор пользователя (сервер определяет пользователя по токену).</param>
    /// <returns>Пользователь или <c>null</c>, если сервер его не нашёл.</returns>
    /// <exception cref="ApiException">Если сервер недоступен.</exception>
    public User? GetUser(int userId)
    {
        ApiResult<UserDto> result = _api.Send<UserDto>(HttpMethod.Get, "api/users/me");
        return result.IsSuccess && result.Data != null ? DtoMapper.ToUser(result.Data) : null;
    }

    /// <summary>
    /// Отправляет запрос на вход или регистрацию и сохраняет полученный токен.
    /// </summary>
    /// <param name="url">Адрес запроса.</param>
    /// <param name="body">Тело запроса.</param>
    /// <returns>Результат операции.</returns>
    private AuthResult Authorize(string url, object body)
    {
        try
        {
            ApiResult<AuthResponse> result = _api.Send<AuthResponse>(HttpMethod.Post, url, body, requireAuth: false);
            if (!result.IsSuccess || result.Data == null)
            {
                return AuthResult.Fail(string.IsNullOrEmpty(result.Error) ? "Не удалось выполнить операцию." : result.Error);
            }

            _tokenStore.Save(result.Data.Token);
            return AuthResult.Success(DtoMapper.ToUser(result.Data.User), result.Data.Token);
        }
        catch (ApiException ex)
        {
            return AuthResult.Fail(ex.Message);
        }
    }
}
