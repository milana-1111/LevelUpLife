using System.Net;
using LevelUpLife.Client;
using LevelUpLife.Core.Enums;
using Xunit;

namespace LevelUpLife.Tests;

/// <summary>
/// Тесты клиентской части: как приложение общается с сервером. Сервер подменён заглушкой.
/// </summary>
public class ApiClientServicesTests
{
    private const string AuthJson =
        "{\"token\":\"ABC123\",\"user\":{\"id\":5,\"username\":\"milana\",\"displayName\":\"Милана\",\"totalXp\":40,\"level\":1}}";

    private static (ApiClient Api, InMemorySessionStore Store, FakeHttpHandler Handler) Create(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var handler = new FakeHttpHandler(respond);
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://test/") };
        var store = new InMemorySessionStore();
        return (new ApiClient(http, store), store, handler);
    }

    [Fact]
    public void Login_Success_SavesTokenAndReturnsUser()
    {
        var (api, store, _) = Create(_ => FakeHttpHandler.Json(HttpStatusCode.OK, AuthJson));
        var auth = new ApiAuthService(api, store);

        var result = auth.Login("milana", "secret1");

        Assert.True(result.IsSuccess);
        Assert.Equal("Милана", result.User!.DisplayName);
        Assert.Equal("ABC123", store.Load());
    }

    [Fact]
    public void Login_WrongPassword_ReturnsServerMessage()
    {
        var (api, store, _) = Create(_ => FakeHttpHandler.Json(HttpStatusCode.Unauthorized, "{\"error\":\"Неверный логин или пароль.\"}"));
        var auth = new ApiAuthService(api, store);

        var result = auth.Login("milana", "bad");

        Assert.False(result.IsSuccess);
        Assert.Equal("Неверный логин или пароль.", result.ErrorMessage);
        Assert.Null(store.Load());
    }

    [Fact]
    public void Login_ServerUnavailable_ReturnsFriendlyMessage()
    {
        var (api, store, _) = Create(_ => throw new HttpRequestException("no connection"));
        var auth = new ApiAuthService(api, store);

        var result = auth.Login("milana", "secret1");

        Assert.False(result.IsSuccess);
        Assert.Contains("сервер", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Requests_SendBearerToken()
    {
        var (api, store, handler) = Create(_ => FakeHttpHandler.Json(HttpStatusCode.OK, "[]"));
        store.Save("MY-TOKEN");
        var habits = new ApiHabitService(api);

        habits.GetCategories();

        Assert.Equal("Bearer", handler.LastRequest!.Headers.Authorization!.Scheme);
        Assert.Equal("MY-TOKEN", handler.LastRequest.Headers.Authorization.Parameter);
    }

    [Fact]
    public void RestoreSession_ExpiredToken_ClearsStore()
    {
        var (api, store, _) = Create(_ => FakeHttpHandler.Json(HttpStatusCode.Unauthorized, "{\"error\":\"Требуется вход в систему.\"}"));
        store.Save("OLD");
        var auth = new ApiAuthService(api, store);

        var result = auth.RestoreSession();

        Assert.False(result.IsSuccess);
        Assert.Null(store.Load());
    }

    [Fact]
    public void RestoreSession_ServerUnavailable_KeepsToken()
    {
        var (api, store, _) = Create(_ => throw new HttpRequestException("down"));
        store.Save("TOKEN");
        var auth = new ApiAuthService(api, store);

        var result = auth.RestoreSession();

        Assert.False(result.IsSuccess);
        Assert.Equal("TOKEN", store.Load());
    }

    [Fact]
    public void Logout_ServerUnavailable_StillClearsToken()
    {
        var (api, store, _) = Create(_ => throw new HttpRequestException("down"));
        store.Save("TOKEN");
        var auth = new ApiAuthService(api, store);

        auth.Logout();

        Assert.Null(store.Load());
    }

    [Fact]
    public void GetHabits_SendsDateAndFlagInQuery()
    {
        var (api, _, handler) = Create(_ => FakeHttpHandler.Json(HttpStatusCode.OK, "[]"));
        var habits = new ApiHabitService(api);

        habits.GetHabits(1, new DateTime(2026, 11, 16), true);

        Assert.Equal("/api/habits?date=2026-11-16&onlyScheduled=true", handler.LastRequest!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public void Add_ServerReturnsError_BecomesValidationError()
    {
        var (api, _, _) = Create(_ => FakeHttpHandler.Json(HttpStatusCode.BadRequest, "{\"error\":\"Название слишком короткое.\"}"));
        var habits = new ApiHabitService(api);

        var result = habits.Add(1, "ab", 1, Difficulty.Easy, "1111111");

        Assert.False(result.IsValid);
        Assert.Equal("Название слишком короткое.", result.ErrorsText);
    }

    [Fact]
    public void Add_SendsHabitAsJson()
    {
        var (api, _, handler) = Create(_ => new HttpResponseMessage(HttpStatusCode.NoContent));
        var habits = new ApiHabitService(api);

        var result = habits.Add(1, "Зарядка", 1, Difficulty.Easy, "1111111");

        Assert.True(result.IsValid);
        Assert.Contains("\"title\":\"Зарядка\"", handler.LastBody);
        Assert.Contains("\"daysOfWeek\":\"1111111\"", handler.LastBody);
    }

    [Fact]
    public void MarkCompleted_MapsServerAnswer()
    {
        var (api, _, handler) = Create(_ => FakeHttpHandler.Json(HttpStatusCode.OK, "{\"xpEarned\":30,\"totalXp\":125,\"level\":2,\"leveledUp\":true}"));
        var habits = new ApiHabitService(api);

        var result = habits.MarkCompleted(1, 7, new DateTime(2026, 11, 16));

        Assert.True(result.IsSuccess);
        Assert.Equal(30, result.XpEarned);
        Assert.True(result.LeveledUp);
        Assert.Equal("/api/habits/7/complete?date=2026-11-16", handler.LastRequest!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public void MarkCompleted_ServerRefuses_ReturnsFail()
    {
        var (api, _, _) = Create(_ => FakeHttpHandler.Json(HttpStatusCode.BadRequest, "{\"error\":\"Привычка уже отмечена выполненной за этот день.\"}"));
        var habits = new ApiHabitService(api);

        var result = habits.MarkCompleted(1, 7, new DateTime(2026, 11, 16));

        Assert.False(result.IsSuccess);
        Assert.Contains("уже отмечена", result.ErrorMessage);
    }

    [Fact]
    public void GetTop_ReadsEntries()
    {
        var (api, _, _) = Create(_ => FakeHttpHandler.Json(HttpStatusCode.OK,
            "[{\"rank\":1,\"userId\":2,\"displayName\":\"Анна\",\"level\":3,\"totalXp\":300}]"));
        var leaderboard = new ApiLeaderboardService(api);

        var top = leaderboard.GetTop(10);

        Assert.Single(top);
        Assert.Equal("Анна", top[0].DisplayName);
        Assert.Equal(300, top[0].TotalXp);
    }

    [Fact]
    public void Settings_BaseAddress_GetsTrailingSlash()
    {
        var settings = new ApiSettings { ApiUrl = "http://192.168.0.10:5080" };

        Assert.Equal("http://192.168.0.10:5080/", settings.GetBaseAddress().ToString());
    }

    [Fact]
    public void Settings_BrokenUrl_FallsBackToDefault()
    {
        var settings = new ApiSettings { ApiUrl = "не адрес" };

        Assert.Equal("http://localhost:5080/", settings.GetBaseAddress().ToString());
    }
}
