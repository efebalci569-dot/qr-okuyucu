using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using QrOkuyucu.Core;

namespace QrOkuyucu.Linux;

internal static class Visuals
{
    private static readonly Dictionary<string, (IBrush Accent, IBrush Soft)> Cache = [];

    public static Geometry Icon(string type) =>
        Application.Current!.TryGetResource(TypeStyle.IconKey(type), null, out var g) && g is Geometry geo ? geo : Geometry.Parse("M0,0");

    public static (IBrush Accent, IBrush Soft) Colors(string type)
    {
        if (Cache.TryGetValue(type, out var b)) return b;
        var c = Color.Parse(TypeStyle.AccentHex(type));
        return Cache[type] = (new ImmutableSolidColorBrush(c), new ImmutableSolidColorBrush(Color.FromArgb(0x24, c.R, c.G, c.B)));
    }
}

public sealed class ResultVm(string text, string format, ParsedContent parsed)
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
    public string FormatSuffix => "  ·  " + Format;

    public Geometry Icon => Visuals.Icon(Type);
    public IBrush Accent => Visuals.Colors(Type).Accent;
    public IBrush AccentSoft => Visuals.Colors(Type).Soft;
}

public sealed class HistoryVm(HistoryEntry entry)
{
    private readonly string _type = ContentParser.Parse(entry.Text).Type;

    public string Text { get; } = entry.Text;
    public string Meta { get; } = $"{entry.Label}  ·  {Storage.RelativeTime(entry.At)}";
    public Geometry Icon => Visuals.Icon(_type);
    public IBrush Accent => Visuals.Colors(_type).Accent;
    public IBrush AccentSoft => Visuals.Colors(_type).Soft;
}
