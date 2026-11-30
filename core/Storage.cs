using System.Text.Json;

namespace QrOkuyucu.Core;

public sealed class HistoryEntry
{
    public string Text { get; set; } = "";
    public string Label { get; set; } = "";
    public string Source { get; set; } = "";
    public DateTime At { get; set; }
}

public sealed class Settings
{
    public bool AutoCopy { get; set; } = true;
    public bool StartWithOs { get; set; }
}

/// <summary>Geçmiş ve ayarlar. Windows: %AppData%\QROkuyucu · Linux: ~/.config/QROkuyucu</summary>
public static class Storage
{
    private const int HistoryMax = 100;

    public static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create), "QROkuyucu");

    private static readonly string HistoryPath = Path.Combine(Dir, "history.json");
    private static readonly string SettingsPath = Path.Combine(Dir, "settings.json");
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static List<HistoryEntry> LoadHistory() => Load<List<HistoryEntry>>(HistoryPath) ?? [];

    public static List<HistoryEntry> AddToHistory(IEnumerable<(string Text, string Label)> items, string source)
    {
        var history = LoadHistory();
        foreach (var (text, label) in items)
        {
            history.RemoveAll(h => h.Text == text); // tekrar okunan en üste
            history.Insert(0, new HistoryEntry { Text = text, Label = label, Source = source, At = DateTime.Now });
        }
        if (history.Count > HistoryMax) history.RemoveRange(HistoryMax, history.Count - HistoryMax);
        Save(HistoryPath, history);
        return history;
    }

    public static void ClearHistory() => Save(HistoryPath, new List<HistoryEntry>());

    public static Settings LoadSettings() => Load<Settings>(SettingsPath) ?? new Settings();

    public static void SaveSettings(Settings s) => Save(SettingsPath, s);

    /// <summary>"şimdi", "5 dk önce", "dün 14:20", "12 Kas"</summary>
    public static string RelativeTime(DateTime at)
    {
        var d = DateTime.Now - at;
        if (d.TotalSeconds < 60) return "şimdi";
        if (d.TotalMinutes < 60) return $"{(int)d.TotalMinutes} dk önce";
        if (at.Date == DateTime.Today) return $"bugün {at:HH:mm}";
        if (at.Date == DateTime.Today.AddDays(-1)) return $"dün {at:HH:mm}";
        string[] months = ["Oca", "Şub", "Mar", "Nis", "May", "Haz", "Tem", "Ağu", "Eyl", "Eki", "Kas", "Ara"];
        return $"{at.Day} {months[at.Month - 1]}";
    }

    private static T? Load<T>(string path)
    {
        try { return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path)) : default; }
        catch { return default; }
    }

    private static void Save<T>(string path, T value)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(path, JsonSerializer.Serialize(value, Json));
        }
        catch { /* disk hatası uygulamayı düşürmesin */ }
    }
}
