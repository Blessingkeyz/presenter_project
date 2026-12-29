using System.IO;
using System.Text.Json;
using BiblePresenter.App.Models;

namespace BiblePresenter.App.Services;

/// <summary>Persists the user's presentation font settings between launches.</summary>
public sealed class SettingsStore
{
    private readonly string _filePath;

    public SettingsStore(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "BiblePresenter", "settings.json");
    }

    public PresentationSettings Load()
    {
        if (!File.Exists(_filePath))
            return new PresentationSettings();

        try
        {
            var json = File.ReadAllText(_filePath);
            var settings = JsonSerializer.Deserialize<PresentationSettings>(json) ?? new PresentationSettings();
            // Older files have no Version field. System.Text.Json keeps the property's initializer (2),
            // so detect the missing field before deciding whether the file needs migrating.
            using (var document = JsonDocument.Parse(json))
            {
                if (document.RootElement.ValueKind != JsonValueKind.Object ||
                    !document.RootElement.TryGetProperty(nameof(PresentationSettings.Version), out _))
                {
                    settings.Version = 0;
                }
            }
            if (settings.Version < 2)
            {
                Migrate(settings);
                Save(settings);
            }
            return settings;
        }
        catch (JsonException)
        {
            return new PresentationSettings();
        }
    }

    /// <summary>
    /// Version 1 stored border size as a percent of the text size (about 1.5) and a separate shadow stroke
    /// (about 5). Version 2 uses OpenSong's model: the border size is its thickness factor (2 = default)
    /// and the shadow is the outlined shape moved down-right. Map old values so existing users keep their
    /// tuning while getting OpenSong's thicker outline and crisp shadow.
    /// </summary>
    private static void Migrate(PresentationSettings settings)
    {
        if (settings.Version >= 2)
            return;

        MigrateStyle(settings.Scripture);
        MigrateStyle(settings.Song);
        settings.Version = 2;
    }

    private static void MigrateStyle(TextStyle style)
    {
        style.BorderSize = Math.Clamp(Math.Round(style.BorderSize * (2.0 / 1.5), 2), 0, 10);
        style.ShadowDistance = Math.Clamp(Math.Round(style.ShadowDistance * (6.5 / 5.0), 2), 0, 20);
        style.ShadowThickness = 0;
    }

    public void Save(PresentationSettings settings)
    {
        var dir = Path.GetDirectoryName(_filePath)!;
        Directory.CreateDirectory(dir);
        File.WriteAllText(_filePath, JsonSerializer.Serialize(settings));
    }
}
