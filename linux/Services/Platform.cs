using System.Net.Sockets;
using System.Text;
using QrOkuyucu.Core;
using SkiaSharp;

namespace QrOkuyucu.Linux.Services;

/// <summary>Resim dosyası / baytları → çekirdek Frame (SkiaSharp ile; beyaz zemine düzleştirir).</summary>
public static class ImageLoader
{
    public static Frame? Load(byte[] data)
    {
        using var src = SKBitmap.Decode(data);
        return src is null ? null : ToFrame(src);
    }

    public static Frame? Load(string path)
    {
        using var src = SKBitmap.Decode(path);
        return src is null ? null : ToFrame(src);
    }

    private static Frame ToFrame(SKBitmap src)
    {
        var info = new SKImageInfo(src.Width, src.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var dst = new SKBitmap(info);
        using (var canvas = new SKCanvas(dst))
        {
            canvas.Clear(SKColors.White); // şeffaf alanlar beyaz olsun
            canvas.DrawBitmap(src, 0, 0);
        }
        return new Frame { Pixels = dst.Bytes, Width = dst.Width, Height = dst.Height };
    }

    public static bool IsImagePath(string p) =>
        new[] { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp", ".ico", ".jfif" }
            .Contains(System.IO.Path.GetExtension(p).ToLowerInvariant());
}

/// <summary>
/// Tek örnek: ikinci çalıştırma (ör. klavye kısayolundan "qr-okuyucu --select")
/// argümanlarını Unix soketiyle çalışan uygulamaya iletir ve kapanır.
/// </summary>
public static class SingleInstance
{
    private static readonly string SocketPath = System.IO.Path.Combine(
        Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR") is { Length: > 0 } run ? run : System.IO.Path.GetTempPath(),
        $"qr-okuyucu-{Environment.UserName}.sock");

    public static bool TryForward(string[] args)
    {
        if (!File.Exists(SocketPath)) return false;
        try
        {
            using var s = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            s.Connect(new UnixDomainSocketEndPoint(SocketPath));
            s.Send(Encoding.UTF8.GetBytes(string.Join('\n', args.Length == 0 ? ["--show"] : args)));
            s.Shutdown(SocketShutdown.Both);
            return true;
        }
        catch { return false; } // bayat soket: sahibi ölmüş
    }

    public static void Listen(Action<string[]> onArgs)
    {
        try { File.Delete(SocketPath); } catch { }
        var server = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            server.Bind(new UnixDomainSocketEndPoint(SocketPath));
            server.Listen(4);
        }
        catch { server.Dispose(); return; }

        new Thread(() =>
        {
            while (true)
            {
                try
                {
                    using var c = server.Accept();
                    using var ns = new NetworkStream(c);
                    using var r = new StreamReader(ns, Encoding.UTF8);
                    var text = r.ReadToEnd();
                    onArgs(text.Split('\n', StringSplitOptions.RemoveEmptyEntries));
                }
                catch { Thread.Sleep(200); }
            }
        }) { IsBackground = true, Name = "single-instance" }.Start();
    }
}

/// <summary>"Uygulama menüsüne ekle": kendini ~/.local/bin'e kopyalar, .desktop + ikon yazar.</summary>
public static class DesktopIntegration
{
    private static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    public static string BinPath => System.IO.Path.Combine(Home, ".local", "bin", "qr-okuyucu");
    private static string DesktopFile => System.IO.Path.Combine(Home, ".local", "share", "applications", "qr-okuyucu.desktop");
    private static string IconFile => System.IO.Path.Combine(Home, ".local", "share", "icons", "hicolor", "256x256", "apps", "qr-okuyucu.png");

    public static bool IsInstalled => File.Exists(DesktopFile) && File.Exists(BinPath);

    public static string Install(Stream iconPng)
    {
        var self = Environment.ProcessPath ?? throw new InvalidOperationException("Uygulama yolu bulunamadı");
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(BinPath)!);
        if (!string.Equals(System.IO.Path.GetFullPath(self), BinPath, StringComparison.Ordinal))
            File.Copy(self, BinPath, overwrite: true);
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(BinPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                                          UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);

        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(IconFile)!);
        using (var fs = File.Create(IconFile)) iconPng.CopyTo(fs);

        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(DesktopFile)!);
        File.WriteAllText(DesktopFile, $"""
            [Desktop Entry]
            Type=Application
            Name=QR Okuyucu
            GenericName=QR Code Reader
            Comment=Ekrandaki QR kodları telefonsuz oku
            Exec="{BinPath}" %f
            Icon=qr-okuyucu
            Terminal=false
            Categories=Utility;Graphics;
            Keywords=qr;barcode;karekod;scan;
            MimeType=image/png;image/jpeg;image/webp;image/bmp;image/gif;
            StartupWMClass=qr-okuyucu
            Actions=Select;Full;

            [Desktop Action Select]
            Name=Alan seçerek oku
            Exec="{BinPath}" --select

            [Desktop Action Full]
            Name=Tüm ekranı tara
            Exec="{BinPath}" --full
            """);
        return BinPath;
    }
}
