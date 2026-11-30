using System.Windows;
using System.Windows.Media;
using QrOkuyucu.Core;

namespace QrOkuyucu;

/// <summary>Tür → ikon geometrisi + renk fırçaları (önbellekli).</summary>
internal static class Visuals
{
    private static readonly Dictionary<string, (Brush Accent, Brush Soft)> Brushes = [];

    public static Geometry Icon(string type) => (Geometry)Application.Current.Resources[TypeStyle.IconKey(type)];

    public static (Brush Accent, Brush Soft) Colors(string type)
    {
        if (Brushes.TryGetValue(type, out var b)) return b;
        var c = (Color)ColorConverter.ConvertFromString(TypeStyle.AccentHex(type));
        var accent = new SolidColorBrush(c); accent.Freeze();
        var soft = new SolidColorBrush(Color.FromArgb(0x24, c.R, c.G, c.B)); soft.Freeze();
        return Brushes[type] = (accent, soft);
    }
}

/// <summary>Sonuç kartı için görünüm modeli.</summary>
public sealed class ResultItem(string text, string format, ParsedContent parsed)
{
    public string Text { get; } = text;
    public string Format { get; } = format;
    public string Label { get; } = parsed.Label;
    public string Type { get; } = parsed.Type;
    public IReadOnlyList<Field> Fields { get; } = parsed.Fields;
    public string? OpenUrl { get; } = parsed.OpenUrl;

    public bool HasFields => Fields.Count > 0;
    public bool ShowText => Fields.Count == 0;
    public bool HasOpen => OpenUrl is not null;
    public string? WifiPassword => Type == "wifi" ? Fields.FirstOrDefault(f => f.Name == "Şifre")?.Value : null;
    public bool HasWifiPassword => WifiPassword is not null;

    public Geometry Icon => Visuals.Icon(Type);
    public Brush Accent => Visuals.Colors(Type).Accent;
    public Brush AccentSoft => Visuals.Colors(Type).Soft;
}

/// <summary>Geçmiş satırı için görünüm modeli.</summary>
public sealed class HistoryItem(HistoryEntry entry)
{
    private readonly string _type = ContentParser.Parse(entry.Text).Type;

    public string Text { get; } = entry.Text;
    public string Label { get; } = entry.Label;
    public string When { get; } = Storage.RelativeTime(entry.At);
    public Geometry Icon => Visuals.Icon(_type);
    public Brush Accent => Visuals.Colors(_type).Accent;
    public Brush AccentSoft => Visuals.Colors(_type).Soft;
}
