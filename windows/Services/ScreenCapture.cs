using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using QrOkuyucu.Core;

namespace QrOkuyucu.Services;

public static class ScreenCapture
{
    /// <summary>Tüm monitörleri kapsayan sanal ekran (fiziksel piksel).</summary>
    public static Rectangle VirtualScreen => new(
        Native.GetSystemMetrics(Native.SM_XVIRTUALSCREEN),
        Native.GetSystemMetrics(Native.SM_YVIRTUALSCREEN),
        Native.GetSystemMetrics(Native.SM_CXVIRTUALSCREEN),
        Native.GetSystemMetrics(Native.SM_CYVIRTUALSCREEN));

    public static Frame CaptureVirtualScreen()
    {
        var vs = VirtualScreen;
        using var bmp = new Bitmap(vs.Width, vs.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
            g.CopyFromScreen(vs.X, vs.Y, 0, 0, vs.Size, CopyPixelOperation.SourceCopy);

        var data = bmp.LockBits(new Rectangle(0, 0, vs.Width, vs.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var buf = new byte[vs.Width * vs.Height * 4];
            for (int y = 0; y < vs.Height; y++)
                Marshal.Copy(data.Scan0 + y * data.Stride, buf, y * vs.Width * 4, vs.Width * 4);
            return new Frame { Pixels = buf, Width = vs.Width, Height = vs.Height, OriginX = vs.X, OriginY = vs.Y };
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }
}
