using System.Text.Json;
using System.Text.Json.Serialization;

namespace LevelUpLife.Client;

/// <summary>
/// Настройки подключения к серверу. Хранятся в файле settings.json рядом с данными приложения.
/// </summary>
public class ApiSettings
{
    /// <summary>Порт сервера по умолчанию.</summary>
    public const int DefaultPort = 5080;

    /// <summary>Адрес сервера по умолчанию.</summary>
    public const string DefaultUrl = "http://localhost:5080";

    /// <summary>Адрес сервера, например «http://192.168.0.10:5080».</summary>
    public string ApiUrl { get; set; } = DefaultUrl;

    /// <summary>Путь к файлу настроек (в сам файл не записывается).</summary>
    [JsonIgnore]
    public string? FilePath { get; private set; }

    /// <summary>
    /// Возвращает адрес сервера в виде, пригодном для запросов: корректный и с «/» в конце.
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
    /// Приводит введённый пользователем адрес к полному виду.
    /// «192.168.0.10» превращается в «http://192.168.0.10:5080», порт по умолчанию — 5080.
    /// </summary>
    /// <param name="input">Адрес, который ввёл пользователь.</param>
    /// <returns>Адрес вида «http://хост:порт» или <c>null</c>, если адрес записан неверно.</returns>
    public static string? Normalize(string? input)
    {
        string text = (input ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            return null;
        }

        if (!text.Contains("://"))
        {
            text = "http://" + text;
        }

        bool valid = Uri.TryCreate(text, UriKind.Absolute, out Uri? uri)
                     && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        if (!valid || string.IsNullOrEmpty(uri!.Host))
        {
            return null;
        }

        string authority = text[(text.IndexOf("://", StringComparison.Ordinal) + 3)..].Split('/')[0];
        bool portGiven = authority.Contains(':');

        var builder = new UriBuilder(uri);
        if (!portGiven)
        {
            builder.Port = DefaultPort;
        }

        return builder.Uri.GetLeftPart(UriPartial.Authority);
    }

    /// <summary>
    /// Сохраняет настройки в файл. Если файл недоступен, настройки остаются только в памяти.
    /// </summary>
    public void Save()
    {
        if (FilePath == null)
        {
            return;
        }

        try
        {
            string? directory = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, WriteOptions));
        }
        catch (IOException)
        {
            // Не удалось записать файл: адрес будет действовать до закрытия приложения.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    /// <summary>
    /// Загружает настройки из файла settings.json. Если файла нет или он повреждён, создаёт настройки по умолчанию.
    /// </summary>
    /// <param name="directory">Папка данных приложения.</param>
    /// <returns>Настройки подключения.</returns>
    public static ApiSettings Load(string directory)
    {
        string path = Path.Combine(directory, "settings.json");

        try
        {
            if (File.Exists(path))
            {
                ApiSettings? loaded = JsonSerializer.Deserialize<ApiSettings>(File.ReadAllText(path), WriteOptions);
                if (loaded != null)
                {
                    loaded.FilePath = path;
                    return loaded;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Файл повреждён или недоступен: возьмём настройки по умолчанию.
        }

        var defaults = new ApiSettings { FilePath = path };
        defaults.Save();
        return defaults;
    }

    private static readonly JsonSerializerOptions WriteOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };
}
