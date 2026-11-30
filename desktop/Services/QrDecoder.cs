using ZXing;
using ZXing.Common;

namespace QrOkuyucu.Services;

public sealed record DecodedCode(string Text, string Format);

public static class QrDecoder
{
    private static readonly List<BarcodeFormat> Formats =
        [BarcodeFormat.QR_CODE, BarcodeFormat.DATA_MATRIX, BarcodeFormat.AZTEC, BarcodeFormat.PDF_417];

    private static BarcodeReaderGeneric CreateReader() => new()
    {
        AutoRotate = true,
        Options = new DecodingOptions
        {
            TryHarder = true,
            TryInverted = true,
            PossibleFormats = Formats,
            CharacterSet = "UTF-8",
        },
    };

    /// <summary>Görüntüdeki tüm kodları bulur. Ağır iş; arka plan iş parçacığında çağırın.</summary>
    public static IReadOnlyList<DecodedCode> Decode(Frame frame)
    {
        if (frame.Width < 8 || frame.Height < 8) return [];

        var found = new Dictionary<string, DecodedCode>();
        var reader = CreateReader();

        // 1) Olduğu gibi
        Collect(reader, frame, found);

        // 2) Büyük görüntü: parça parça tara — küçük ve birden çok QR'ı yakalar
        int maxDim = Math.Max(frame.Width, frame.Height);
        if (maxDim > 1600)
        {
            const int tile = 1100, step = 750;
            for (int y = 0; y < frame.Height; y += step)
            {
                for (int x = 0; x < frame.Width; x += step)
                {
                    int w = Math.Min(tile, frame.Width - x), h = Math.Min(tile, frame.Height - y);
                    if (w >= 64 && h >= 64)
                        Collect(reader, frame.Crop(new System.Windows.Int32Rect(x, y, w, h)), found);
                    if (x + tile >= frame.Width) break;
                }
                if (y + tile >= frame.Height) break;
            }
        }

        // 3) Hâlâ yoksa ve görüntü küçükse büyüt (ekranda minik QR)
        if (found.Count == 0 && maxDim < 1400)
        {
            int factor = maxDim < 450 ? 3 : 2;
            Collect(reader, frame.Upscale(factor), found);
        }

        return [.. found.Values];
    }

    private static void Collect(BarcodeReaderGeneric reader, Frame frame, Dictionary<string, DecodedCode> found)
    {
        // Alfa kanalını tam opak yap: ZXing alfayı beyazla karıştırır, şeffaf pano görüntülerinde her şey beyaz olur
        var px = (byte[])frame.Pixels.Clone();
        for (int i = 3; i < px.Length; i += 4) px[i] = 255;

        var source = new RGBLuminanceSource(px, frame.Width, frame.Height, RGBLuminanceSource.BitmapFormat.BGRA32);
        Result[]? results;
        try { results = reader.DecodeMultiple(source); }
        catch { results = null; }
        if (results is null) return;

        foreach (var r in results)
        {
            if (string.IsNullOrEmpty(r.Text)) continue;
            found.TryAdd(r.Text, new DecodedCode(r.Text, r.BarcodeFormat switch
            {
                BarcodeFormat.QR_CODE => "QR",
                BarcodeFormat.DATA_MATRIX => "Data Matrix",
                BarcodeFormat.AZTEC => "Aztec",
                BarcodeFormat.PDF_417 => "PDF417",
                _ => r.BarcodeFormat.ToString(),
            }));
        }
    }
}
