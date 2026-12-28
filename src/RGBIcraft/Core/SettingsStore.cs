using System.Text.Json;

namespace RGBIcraft.Core;

public static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    public static string SettingsPath => Path.Combine(Log.DirectoryPath, "settings.json");

    public static LightingSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                return new LightingSettings();
            }

            var json = File.ReadAllText(SettingsPath);
            var settings = JsonSerializer.Deserialize<LightingSettings>(json, JsonOptions) ?? new LightingSettings();
            settings.Normalize();
            return settings;
        }
        catch (Exception error)
        {
            Log.Warn(Loc.T($"Não foi possível ler as configurações; usando padrões: {error.Message}", $"Could not read the settings; using defaults: {error.Message}"));
            return new LightingSettings();
        }
    }

    public static void Save(LightingSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Log.DirectoryPath);
            var json = JsonSerializer.Serialize(settings, JsonOptions);
            var temp = SettingsPath + ".tmp";
            File.WriteAllText(temp, json);
            File.Move(temp, SettingsPath, overwrite: true);
        }
        catch (Exception error)
        {
            Log.Warn(Loc.T($"Não foi possível salvar as configurações: {error.Message}", $"Could not save the settings: {error.Message}"));
        }
    }

}
