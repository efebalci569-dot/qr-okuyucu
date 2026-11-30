namespace QrOkuyucu.Core;

/// <summary>İçerik türüne göre renk + ikon (Windows, Linux ve eklenti aynı paleti kullanır).</summary>
public static class TypeStyle
{
    /// <summary>#RRGGBB vurgu rengi.</summary>
    public static string AccentHex(string type) => type switch
    {
        "url" => "#38BDF8",
        "wifi" => "#A78BFA",
        "email" => "#F472B6",
        "phone" => "#34D399",
        "sms" => "#4ADE80",
        "contact" => "#FBBF24",
        "geo" => "#FB7185",
        "otp" => "#F59E0B",
        _ => "#94A3B8",
    };

    /// <summary>Kaynak sözlüğündeki ikon anahtarı: "Icon.url" vb.</summary>
    public static string IconKey(string type) => type switch
    {
        "url" or "wifi" or "email" or "phone" or "sms" or "contact" or "geo" or "otp" => "Icon." + type,
        _ => "Icon.text",
    };
}
