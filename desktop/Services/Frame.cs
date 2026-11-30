using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace QrOkuyucu.Services;

/// <summary>BGRA32 piksel tamponu. Origin: sanal ekrandaki sol üst köşe (fiziksel piksel).</summary>
public sealed class Frame
{
    public required byte[] Pixels { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    public int OriginX { get; init; }
    public int OriginY { get; init; }
    public int Stride => Width * 4;

    public Frame Crop(Int32Rect r)
    {
        int x = Math.Clamp(r.X, 0, Width), y = Math.Clamp(r.Y, 0, Height);
        int w = Math.Clamp(r.Width, 0, Width - x), h = Math.Clamp(r.Height, 0, Height - y);
        var buf = new byte[w * h * 4];
        for (int row = 0; row < h; row++)
            Buffer.BlockCopy(Pixels, (y + row) * Stride + x * 4, buf, row * w * 4, w * 4);
        return new Frame { Pixels = buf, Width = w, Height = h, OriginX = OriginX + x, OriginY = OriginY + y };
    }

    /// <summary>En yakın komşu ile tam sayı katı büyütme (QR kenarları keskin kalır).</summary>
    public Frame Upscale(int factor)
    {
        int w = Width * factor, h = Height * factor;
        var buf = new byte[w * h * 4];
        for (int y = 0; y < h; y++)
        {
            int srcRow = (y / factor) * Stride;
            int dstRow = y * w * 4;
            for (int x = 0; x < w; x++)
                Buffer.BlockCopy(Pixels, srcRow + (x / factor) * 4, buf, dstRow + x * 4, 4);
        }
        return new Frame { Pixels = buf, Width = w, Height = h, OriginX = OriginX, OriginY = OriginY };
    }

    public BitmapSource ToBitmapSource()
    {
        var bmp = BitmapSource.Create(Width, Height, 96, 96, PixelFormats.Bgra32, null, Pixels, Stride);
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
