using System.Diagnostics;

namespace QrOkuyucu.Linux.Services;

public enum CaptureMode { Region, Full }

/// <summary>Ok: dosya hazır · Cancelled: kullanıcı Esc'e bastı · Error: araç yok / başarısız</summary>
public sealed record CaptureResult(string? Path, bool Cancelled, string? Error);

/// <summary>
/// Linux'ta ekran görüntüsü masaüstüne göre farklı araçlarla alınır (Wayland güvenlik gereği
/// uygulamaların ekranı doğrudan okumasına izin vermez). Kurulu ve masaüstüne uyan ilk araç kullanılır.
/// </summary>
public static class LinuxCapture
{
    public static bool IsWayland =>
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")) ||
        string.Equals(Environment.GetEnvironmentVariable("XDG_SESSION_TYPE"), "wayland", StringComparison.OrdinalIgnoreCase);

    private static string Desktop => (Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP") ?? "").ToUpperInvariant();

    public const string InstallHint =
        "Ekran görüntüsü aracı bulunamadı. Birini kur:\n" +
        "• GNOME: sudo apt install gnome-screenshot\n" +
        "• KDE: spectacle (genelde kurulu)\n" +
        "• Sway / Hyprland: sudo apt install grim slurp\n" +
        "• Diğer X11: sudo apt install maim  (veya flameshot)";

    /// <summary>Kullanılabilir araçların adları (ayarlar ekranında gösterilir).</summary>
    public static IReadOnlyList<string> AvailableTools() =>
        new[] { "spectacle", "gnome-screenshot", "grim", "slurp", "flameshot", "maim", "scrot", "import" }.Where(Has).ToList();

    public static async Task<CaptureResult> CaptureAsync(CaptureMode mode)
    {
        var file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"qr-okuyucu-{Guid.NewGuid():N}.png");
        bool region = mode == CaptureMode.Region;

        foreach (var tool in Candidates())
        {
            if (!Has(tool)) continue;
            int code;
            switch (tool)
            {
                case "spectacle":
                    code = await Run("spectacle", region ? ["-b", "-n", "-r", "-o", file] : ["-b", "-n", "-f", "-o", file]);
                    break;
                case "gnome-screenshot":
                    code = await Run("gnome-screenshot", region ? ["-a", "-f", file] : ["-f", file]);
                    break;
                case "grim":
                    if (region)
                    {
                        if (!Has("slurp")) continue;
                        var (sc, geo) = await RunOut("slurp", []);
                        if (sc != 0 || string.IsNullOrWhiteSpace(geo)) return new(null, true, null);
                        code = await Run("grim", ["-g", geo.Trim(), file]);
                    }
                    else code = await Run("grim", [file]);
                    break;
                case "flameshot":
                    code = await RunToFile("flameshot", region ? ["gui", "--raw"] : ["full", "--raw"], file);
                    break;
                case "maim":
                    code = await Run("maim", region ? ["-s", "-u", file] : ["-u", file]);
                    break;
                case "scrot":
                    code = await Run("scrot", region ? ["-s", "-o", file] : ["-o", file]);
                    break;
                case "import":
                    code = await Run("import", region ? [file] : ["-window", "root", file]);
                    break;
                default: continue;
            }

            if (File.Exists(file) && new FileInfo(file).Length > 0) return new(file, false, null);
            // Etkileşimli araç dosya üretmeden kapandıysa kullanıcı iptal etmiştir
            if (region) return new(null, true, null);
            if (code != 0) continue; // tam ekran başarısız → sıradaki aracı dene
        }
        return new(null, false, InstallHint);
    }

    /// <summary>Masaüstüne en uygun araç sırası.</summary>
    private static IEnumerable<string> Candidates()
    {
        var d = Desktop;
        if (d.Contains("KDE")) yield return "spectacle";
        if (d.Contains("GNOME") || d.Contains("UNITY") || d.Contains("CINNAMON") || d.Contains("BUDGIE")) yield return "gnome-screenshot";
        if (IsWayland)
        {
            yield return "grim";
            yield return "flameshot";
            yield return "spectacle";
            yield return "gnome-screenshot";
        }
        else
        {
            yield return "maim";
            yield return "flameshot";
            yield return "scrot";
            yield return "spectacle";
            yield return "gnome-screenshot";
            yield return "import";
        }
    }

    // ---------- Pano ----------

    /// <summary>Panodaki resmi PNG baytları olarak döndürür (wl-paste veya xclip).</summary>
    public static async Task<byte[]?> ReadClipboardImageAsync()
    {
        if (IsWayland && Has("wl-paste"))
        {
            var (code, types) = await RunOut("wl-paste", ["--list-types"]);
            var type = code == 0 ? PickImageType(types) : null;
            if (type is not null) return await RunBytes("wl-paste", ["--no-newline", "--type", type]);
        }
        if (Has("xclip"))
        {
            var (code, types) = await RunOut("xclip", ["-selection", "clipboard", "-t", "TARGETS", "-o"]);
            var type = code == 0 ? PickImageType(types) : null;
            if (type is not null) return await RunBytes("xclip", ["-selection", "clipboard", "-t", type, "-o"]);
        }
        return null;
    }

    public static bool HasClipboardTool => (IsWayland && Has("wl-paste")) || Has("xclip");

    private static string? PickImageType(string types)
    {
        var list = types.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return list.FirstOrDefault(t => t == "image/png") ?? list.FirstOrDefault(t => t.StartsWith("image/"));
    }

    // ---------- Yardımcılar ----------

    public static bool Has(string cmd)
    {
        var path = Environment.GetEnvironmentVariable("PATH") ?? "";
        return path.Split(':', StringSplitOptions.RemoveEmptyEntries).Any(dir => File.Exists(System.IO.Path.Combine(dir, cmd)));
    }

    private static ProcessStartInfo Psi(string file, string[] args, bool redirect)
    {
        var psi = new ProcessStartInfo(file) { UseShellExecute = false, RedirectStandardOutput = redirect, RedirectStandardError = true };
        foreach (var a in args) psi.ArgumentList.Add(a);
        return psi;
    }

    private static async Task<int> Run(string file, string[] args)
    {
        try
        {
            using var p = Process.Start(Psi(file, args, false))!;
            await p.WaitForExitAsync();
            return p.ExitCode;
        }
        catch { return -1; }
    }

    private static async Task<(int, string)> RunOut(string file, string[] args)
    {
        try
        {
            using var p = Process.Start(Psi(file, args, true))!;
            var output = await p.StandardOutput.ReadToEndAsync();
            await p.WaitForExitAsync();
            return (p.ExitCode, output);
        }
        catch { return (-1, ""); }
    }

    private static async Task<byte[]?> RunBytes(string file, string[] args)
    {
        try
        {
            using var p = Process.Start(Psi(file, args, true))!;
            using var ms = new MemoryStream();
            await p.StandardOutput.BaseStream.CopyToAsync(ms);
            await p.WaitForExitAsync();
            return p.ExitCode == 0 && ms.Length > 0 ? ms.ToArray() : null;
        }
        catch { return null; }
    }

    private static async Task<int> RunToFile(string file, string[] args, string outFile)
    {
        var bytes = await RunBytes(file, args);
        if (bytes is null) return 1;
        await File.WriteAllBytesAsync(outFile, bytes);
        return 0;
    }

    public static void OpenUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return;
        if (uri.Scheme is not ("http" or "https" or "mailto" or "tel")) return;
        try
        {
            if (OperatingSystem.IsLinux()) Process.Start(Psi("xdg-open", [uri.AbsoluteUri], false));
            else Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch { }
    }

    /// <summary>Masaüstü bildirimi (notify-send varsa).</summary>
    public static void Notify(string title, string body)
    {
        if (!Has("notify-send")) return;
        try { Process.Start(Psi("notify-send", ["-a", "QR Okuyucu", "-i", "qr-okuyucu", title, body], false)); } catch { }
    }
}
