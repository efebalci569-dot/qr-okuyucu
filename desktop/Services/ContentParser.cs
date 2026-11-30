using System.Text;
using System.Text.RegularExpressions;

namespace QrOkuyucu.Services;

public sealed record Field(string Name, string Value);

public sealed record ParsedContent(string Type, string Label, IReadOnlyList<Field> Fields, string? OpenUrl);

/// <summary>QR metnini anlamlı türe çevirir (eklentideki lib/decode.js ile aynı kurallar).</summary>
public static partial class ContentParser
{
    public static ParsedContent Parse(string text)
    {
        var t = (text ?? "").Trim();
        var fields = new List<Field>();

        if (HttpUrl().IsMatch(t))
            return new("url", "Bağlantı", fields, t);

        if (WwwUrl().IsMatch(t))
            return new("url", "Bağlantı", fields, "https://" + t);

        if (t.StartsWith("WIFI:", StringComparison.OrdinalIgnoreCase))
        {
            var f = KeyValues(t[5..]);
            fields.Add(new("Ağ adı", f.GetValueOrDefault("S", "")));
            if (f.TryGetValue("P", out var p) && p.Length > 0) fields.Add(new("Şifre", p));
            fields.Add(new("Güvenlik", f.TryGetValue("T", out var sec) && sec.Length > 0 ? sec : "Açık"));
            if (string.Equals(f.GetValueOrDefault("H"), "true", StringComparison.OrdinalIgnoreCase))
                fields.Add(new("Gizli ağ", "Evet"));
            return new("wifi", "Wi-Fi", fields, null);
        }

        if (t.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
        {
            fields.Add(new("Adres", Uri.UnescapeDataString(t[7..].Split('?')[0])));
            return new("email", "E-posta", fields, t);
        }

        if (t.StartsWith("MATMSG:", StringComparison.OrdinalIgnoreCase))
        {
            var f = KeyValues(t[7..]);
            var to = f.GetValueOrDefault("TO", "");
            fields.Add(new("Adres", to));
            if (f.TryGetValue("SUB", out var sub)) fields.Add(new("Konu", sub));
            return new("email", "E-posta", fields, to.Length > 0 ? "mailto:" + to : null);
        }

        if (t.StartsWith("tel:", StringComparison.OrdinalIgnoreCase))
        {
            fields.Add(new("Numara", t[4..]));
            return new("phone", "Telefon", fields, t);
        }

        if (t.StartsWith("SMSTO:", StringComparison.OrdinalIgnoreCase))
        {
            var parts = t[6..].Split(':', 2);
            fields.Add(new("Numara", parts[0]));
            if (parts.Length > 1) fields.Add(new("Mesaj", parts[1]));
            return new("sms", "SMS", fields, null);
        }

        if (t.StartsWith("BEGIN:VCARD", StringComparison.OrdinalIgnoreCase))
        {
            var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            { ["FN"] = "Ad", ["TEL"] = "Telefon", ["EMAIL"] = "E-posta", ["ORG"] = "Kurum", ["TITLE"] = "Unvan", ["URL"] = "Web", ["ADR"] = "Adres" };
            foreach (var line in t.Split('\n'))
            {
                var m = VCardLine().Match(line.TrimEnd('\r'));
                if (m.Success && m.Groups[2].Value.Trim().Length > 0)
                    fields.Add(new(names[m.Groups[1].Value], Regex.Replace(m.Groups[2].Value, ";+", " ").Trim()));
            }
            return new("contact", "Kişi kartı", fields, null);
        }

        if (t.StartsWith("MECARD:", StringComparison.OrdinalIgnoreCase))
        {
            var f = KeyValues(t[7..]);
            if (f.TryGetValue("N", out var n)) fields.Add(new("Ad", n.Replace(',', ' ')));
            if (f.TryGetValue("TEL", out var tel)) fields.Add(new("Telefon", tel));
            if (f.TryGetValue("EMAIL", out var em)) fields.Add(new("E-posta", em));
            return new("contact", "Kişi kartı", fields, null);
        }

        if (t.StartsWith("geo:", StringComparison.OrdinalIgnoreCase))
        {
            var parts = t[4..].Split([',', '?']);
            var lat = parts[0]; var lon = parts.Length > 1 ? parts[1] : "";
            fields.Add(new("Koordinat", $"{lat}, {lon}"));
            var url = $"https://www.openstreetmap.org/?mlat={Uri.EscapeDataString(lat)}&mlon={Uri.EscapeDataString(lon)}#map=17/{Uri.EscapeDataString(lat)}/{Uri.EscapeDataString(lon)}";
            return new("geo", "Konum", fields, url);
        }

        if (t.StartsWith("otpauth://", StringComparison.OrdinalIgnoreCase))
            return new("otp", "2FA anahtarı", fields, null);

        return new("text", "Metin", fields, null);
    }

    /// <summary>"S:Ev\;Ağı;T:WPA;P:1234;;" → {S: "Ev;Ağı", T: "WPA", P: "1234"}</summary>
    public static Dictionary<string, string> KeyValues(string s)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var key = new StringBuilder(); var val = new StringBuilder();
        bool inVal = false;
        for (int i = 0; i < s.Length; i++)
        {
            char ch = s[i];
            if (ch == '\\' && i + 1 < s.Length) { (inVal ? val : key).Append(s[++i]); continue; }
            if (!inVal && ch == ':') { inVal = true; continue; }
            if (ch == ';')
            {
                if (key.Length > 0) result[key.ToString()] = val.ToString();
                key.Clear(); val.Clear(); inVal = false; continue;
            }
            (inVal ? val : key).Append(ch);
        }
        if (key.Length > 0) result[key.ToString()] = val.ToString();
        return result;
    }

    [GeneratedRegex(@"^https?://\S+$", RegexOptions.IgnoreCase)] private static partial Regex HttpUrl();
    [GeneratedRegex(@"^www\.\S+\.\S+$", RegexOptions.IgnoreCase)] private static partial Regex WwwUrl();
    [GeneratedRegex(@"^(FN|TEL|EMAIL|ORG|TITLE|URL|ADR)[^:]*:(.*)$", RegexOptions.IgnoreCase)] private static partial Regex VCardLine();
}
