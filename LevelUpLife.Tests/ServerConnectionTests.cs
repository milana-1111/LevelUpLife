using System.Net;
using LevelUpLife.Client;
using Xunit;

namespace LevelUpLife.Tests;

/// <summary>
/// Тесты ввода адреса сервера и проверки связи.
/// </summary>
public class ServerConnectionTests
{
    [Theory]
    [InlineData("192.168.0.10", "http://192.168.0.10:5080")]
    [InlineData("192.168.0.10:6000", "http://192.168.0.10:6000")]
    [InlineData("http://192.168.0.10:5080", "http://192.168.0.10:5080")]
    [InlineData("http://localhost", "http://localhost:5080")]
    [InlineData("  localhost  ", "http://localhost:5080")]
    [InlineData("http://192.168.0.10:5080/api/health", "http://192.168.0.10:5080")]
    public void Normalize_BuildsFullAddress(string input, string expected)
    {
        Assert.Equal(expected, ApiSettings.Normalize(input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a b")]
    [InlineData("ftp://192.168.0.10")]
    public void Normalize_BadAddress_ReturnsNull(string input)
    {
        Assert.Null(ApiSettings.Normalize(input));
    }

    [Fact]
    public void Normalize_Null_ReturnsNull()
    {
        Assert.Null(ApiSettings.Normalize(null));
    }

    [Fact]
    public void TrySetUrl_ValidAddress_IsStored()
    {
        var settings = new ApiSettings();
        var api = new ApiClient(new HttpClient(), new InMemorySessionStore(), settings);
        var connection = new ServerConnection(settings, api);

        bool ok = connection.TrySetUrl("192.168.0.10", out string error);

        Assert.True(ok);
        Assert.Equal(string.Empty, error);
        Assert.Equal("http://192.168.0.10:5080", connection.ServerUrl);
    }

    [Fact]
    public void TrySetUrl_BadAddress_KeepsOldAndReturnsError()
    {
        var settings = new ApiSettings();
        var api = new ApiClient(new HttpClient(), new InMemorySessionStore(), settings);
        var connection = new ServerConnection(settings, api);

        bool ok = connection.TrySetUrl("a b", out string error);

        Assert.False(ok);
        Assert.NotEmpty(error);
        Assert.Equal(ApiSettings.DefaultUrl, connection.ServerUrl);
    }

    [Fact]
    public void Requests_GoToAddressFromSettings_AndFollowChanges()
    {
        var handler = new FakeHttpHandler(_ => FakeHttpHandler.Json(HttpStatusCode.OK, "[]"));
        var settings = new ApiSettings { ApiUrl = "http://192.168.0.10:5080" };
        var api = new ApiClient(new HttpClient(handler), new InMemorySessionStore(), settings);
        var habits = new ApiHabitService(api);

        habits.GetCategories();
        Assert.Equal("http://192.168.0.10:5080/api/categories", handler.LastRequest!.RequestUri!.ToString());

        settings.ApiUrl = "http://10.0.0.5:5080";
        habits.GetCategories();
        Assert.Equal("http://10.0.0.5:5080/api/categories", handler.LastRequest!.RequestUri!.ToString());
    }

    [Fact]
    public void Check_ServerAnswers_ReturnsTrue()
    {
        var handler = new FakeHttpHandler(_ => FakeHttpHandler.Json(HttpStatusCode.OK, "{\"status\":\"ok\"}"));
        var settings = new ApiSettings { ApiUrl = "http://test:5080" };
        var connection = new ServerConnection(settings, new ApiClient(new HttpClient(handler), new InMemorySessionStore(), settings));

        bool available = connection.Check(out string message);

        Assert.True(available);
        Assert.Equal("Сервер доступен.", message);
    }

    [Fact]
    public void Check_ServerDown_ReturnsFalseWithMessage()
    {
        var handler = new FakeHttpHandler(_ => throw new HttpRequestException("down"));
        var settings = new ApiSettings { ApiUrl = "http://test:5080" };
        var connection = new ServerConnection(settings, new ApiClient(new HttpClient(handler), new InMemorySessionStore(), settings));

        bool available = connection.Check(out string message);

        Assert.False(available);
        Assert.Contains("сервер", message, StringComparison.OrdinalIgnoreCase);
    }
}
