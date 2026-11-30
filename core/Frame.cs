namespace QrOkuyucu.Core;

/// <summary>BGRA32 piksel tamponu (platformdan bağımsız).
/// Origin: sanal ekrandaki sol üst köşe (fiziksel piksel).</summary>
public sealed class Frame
{
    public required byte[] Pixels { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    public int OriginX { get; init; }
    public int OriginY { get; init; }
    public int Stride => Width * 4;

    public Frame Crop(int x, int y, int width, int height)
    {
        x = Math.Clamp(x, 0, Width); y = Math.Clamp(y, 0, Height);
        int w = Math.Clamp(width, 0, Width - x), h = Math.Clamp(height, 0, Height - y);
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
}
