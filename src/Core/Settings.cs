using System.Text.Json;
using System.Text.Json.Serialization;

namespace ReDownload.Core;

/// <summary>What the app remembers. A null path means "use the default".</summary>
public sealed record Settings
{
    public Quality Quality { get; init; } = Quality.Best;
    public CustomQuality Custom { get; init; } = new();
    public bool ExactCut { get; init; }
    public bool OpenWhenDone { get; init; }
    public bool CloseWhenDone { get; init; }
    public bool LoadPictures { get; init; } = true;
    public bool LightTheme { get; init; }
    public string? OutputFolder { get; init; }
    public string? CookiesFile { get; init; }

    // C:\Users\<you>\AppData\Roaming\ReDownload\settings.json
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ReDownload", "settings.json");

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }, // "P1080" instead of 1
    };

    public static Settings Load()
    {
        try
        {
            return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath), Json) ?? new Settings();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return new Settings(); // first start, or a damaged file
        }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Json));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Forgetting a choice shouldn't stop a download
        }
    }
}
