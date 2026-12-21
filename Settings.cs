using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nightcap;

/// <summary>User preferences stored in %AppData%\Nightcap\settings.json.</summary>
public sealed class Settings
{
    public Lang? Language { get; set; }
    public PowerAction Action { get; set; } = PowerAction.Shutdown;
    public int Minutes { get; set; } = 60;
    public bool UseAt { get; set; }
    public string AtTime { get; set; } = "23:30";
    public bool Force { get; set; }
    public ThemeMode Theme { get; set; } = ThemeMode.System;
    /// <summary>"#RRGGBB" or null for the Windows accent.</summary>
    public string? Accent { get; set; }
    public bool KeepAwake { get; set; }
    public bool KeepDisplayOn { get; set; }

    static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Nightcap", "settings.json");

    static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath), Options) ?? new();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { }
        return new();
    }

    [JsonIgnore]
    internal bool IsTemporary { get; set; }

    public void Save()
    {
        if (IsTemporary) return;
        string temp = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(temp, JsonSerializer.Serialize(this, Options));
            File.Move(temp, FilePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(temp); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
        }
    }
}
