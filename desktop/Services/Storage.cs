using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace QrOkuyucu.Services;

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
    public bool StartWithWindows { get; set; }
}

/// <summary>%AppData%\QROkuyucu altında geçmiş ve ayarlar.</summary>
public static class Storage
{
    private const int HistoryMax = 100;
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunName = "QROkuyucu";

    private static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "QROkuyucu");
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

    public static void SaveSettings(Settings s)
    {
        Save(SettingsPath, s);
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key is null) return;
            if (s.StartWithWindows) key.SetValue(RunName, $"\"{Environment.ProcessPath}\" --tray");
            else key.DeleteValue(RunName, throwOnMissingValue: false);
        }
        catch { /* kayıt defteri erişimi yoksa sessizce geç */ }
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
