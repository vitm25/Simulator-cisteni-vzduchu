using System;
using System.IO;
using System.Text.Json;

namespace SimulatorCisteniVzduchu.Systems;

/// <summary>
/// Nastavení, které si hra pamatuje mezi spuštěními (zvuk, celá obrazovka).
/// Ukládá se zvlášť od rozehrané hry do
/// %LocalAppData%\SimulatorCisteniVzduchu\settings.json – nová hra ho tedy nesmaže.
/// </summary>
public class Settings
{
    public bool SoundOn { get; set; } = true;
    public bool FullScreen { get; set; } = true;

    public static Settings Current { get; private set; } = new();

    private static string FilePath => Path.Combine(SaveSystem.Folder, "settings.json");

    public static void Load()
    {
        try
        {
            if (File.Exists(FilePath))
                Current = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
        }
        catch (Exception e)
        {
            Console.WriteLine($"Nepodařilo se načíst nastavení: {e.Message}");
            Current = new Settings();
        }
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(SaveSystem.Folder);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception e)
        {
            Console.WriteLine($"Nepodařilo se uložit nastavení: {e.Message}");
        }
    }

    /// <summary>Zapne / vypne zvuk a zapamatuje si to.</summary>
    public static void ToggleSound()
    {
        Sounds.ToggleMute();
        Current.SoundOn = !Sounds.Muted;
        Save();
    }
}
