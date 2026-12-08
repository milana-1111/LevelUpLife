using System.Text.Json;

namespace LevelUpLife.Client;

/// <summary>
/// Настройки подключения к серверу. Хранятся в файле settings.json рядом с данными приложения.
/// </summary>
public class ApiSettings
{
    /// <summary>Адрес сервера по умолчанию.</summary>
    public const string DefaultUrl = "http://localhost:5080";

    /// <summary>Адрес сервера, например «http://192.168.0.10:5080».</summary>
    public string ApiUrl { get; set; } = DefaultUrl;

    /// <summary>
    /// Возвращает адрес сервера в виде, пригодном для HttpClient: корректный и с «/» в конце.
    /// Если адрес записан неверно, возвращает адрес по умолчанию.
    /// </summary>
    /// <returns>Адрес сервера.</returns>
    public Uri GetBaseAddress()
    {
        string url = (ApiUrl ?? string.Empty).Trim();
        if (!url.EndsWith('/'))
        {
            url += "/";
        }

        bool valid = Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)
                     && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        return valid ? uri! : new Uri(DefaultUrl + "/");
    }

    /// <summary>
    /// Загружает настройки из файла settings.json. Если файла нет или он повреждён, создаёт его с настройками по умолчанию.
    /// </summary>
    /// <param name="directory">Папка данных приложения.</param>
    /// <returns>Настройки подключения.</returns>
    public static ApiSettings Load(string directory)
    {
        string path = Path.Combine(directory, "settings.json");
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };

        try
        {
            if (File.Exists(path))
            {
                ApiSettings? loaded = JsonSerializer.Deserialize<ApiSettings>(File.ReadAllText(path), options);
                if (loaded != null)
                {
                    return loaded;
                }
            }

            var defaults = new ApiSettings();
            Directory.CreateDirectory(directory);
            File.WriteAllText(path, JsonSerializer.Serialize(defaults, options));
            return defaults;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new ApiSettings();
        }
    }
}
