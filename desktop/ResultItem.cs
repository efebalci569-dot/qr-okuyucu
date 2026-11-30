using QrOkuyucu.Services;

namespace QrOkuyucu;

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
    public string ChipText => Format == "QR" ? Label : $"{Label} · {Format}";
}
