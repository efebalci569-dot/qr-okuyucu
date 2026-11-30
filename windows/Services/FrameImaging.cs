using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using QrOkuyucu.Core;

namespace QrOkuyucu.Services;

/// <summary>Çekirdek Frame ↔ WPF görüntü dönüşümleri.</summary>
public static class FrameImaging
{
    public static BitmapSource ToBitmapSource(this Frame f)
    {
        var bmp = BitmapSource.Create(f.Width, f.Height, 96, 96, PixelFormats.Bgra32, null, f.Pixels, f.Stride);
        bmp.Freeze();
        return bmp;
    }

    public static Frame FromBitmapSource(BitmapSource src)
    {
        var conv = new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0);
        int w = conv.PixelWidth, h = conv.PixelHeight;
        var buf = new byte[w * h * 4];
        conv.CopyPixels(buf, w * 4, 0);
        return new Frame { Pixels = buf, Width = w, Height = h };
    }

    public static Frame FromFile(string path)
    {
        using var fs = File.OpenRead(path);
        var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        return FromBitmapSource(decoder.Frames[0]);
    }
}

/// <summary>"Windows ile başlat": HKCU\...\Run</summary>
public static class Autostart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunName = "QROkuyucu";

    public static void Apply(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key is null) return;
            if (enabled) key.SetValue(RunName, $"\"{Environment.ProcessPath}\" --tray");
            else key.DeleteValue(RunName, throwOnMissingValue: false);
        }
        catch { /* kayıt defteri erişimi yoksa sessizce geç */ }
    }
}
