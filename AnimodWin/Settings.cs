using System.Text.Json;

namespace AnimodWin;

public class Mod
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N").Substring(0, 8);
    public string Name { get; set; } = "Mod";
    public string VideoPath { get; set; } = "";
}

public class AppSettings
{
    public List<Mod> Mods { get; set; } = new();
    public string? ActiveModId { get; set; }

    public double Speed { get; set; } = 1.0;
    /// <summary>true = يملأ الشاشة بالقص، false = يظهر كاملاً مع أطراف سوداء</summary>
    public bool FillScreen { get; set; } = true;

    public bool PauseWhenCovered { get; set; } = true;
    public bool SaverEnabled { get; set; } = true;
    public int SaverThreshold { get; set; } = 20;

    public bool ScheduleEnabled { get; set; } = false;
    public string? DayModId { get; set; }
    public string? NightModId { get; set; }
    public int DayHour { get; set; } = 7;
    public int NightHour { get; set; } = 19;

    public bool StartWithWindows { get; set; } = false;

    // ---------------------------------------------------------------
    private static string Dir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "animod");
    private static string FilePath => Path.Combine(Dir, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath));
                if (s != null) return s;
            }
        }
        catch { /* ملف تالف: نبدأ من جديد */ }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath,
                JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }

    public Mod? Active => Mods.FirstOrDefault(m => m.Id == ActiveModId) ?? Mods.FirstOrDefault();
}
