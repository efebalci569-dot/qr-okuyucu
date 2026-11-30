using Avalonia;
using QrOkuyucu.Linux.Services;

namespace QrOkuyucu.Linux;

internal static class Program
{
    /// <summary>
    /// qr-okuyucu               → pencereyi aç
    /// qr-okuyucu --select      → alan seçerek oku (sistem kısayoluna bağlanır)
    /// qr-okuyucu --full        → tüm ekranı tara
    /// qr-okuyucu resim.png     → dosyadaki QR'ı oku
    /// </summary>
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Contains("--help") || args.Contains("-h"))
        {
            Console.WriteLine("QR Okuyucu — ekrandaki QR kodları telefonsuz oku\n\n" +
                              "  qr-okuyucu             pencereyi aç\n" +
                              "  qr-okuyucu --select    alan seçerek oku (klavye kısayoluna bağla)\n" +
                              "  qr-okuyucu --full      tüm ekranı tara\n" +
                              "  qr-okuyucu RESİM       resim dosyasındaki QR'ı oku\n" +
                              "  qr-okuyucu --install   uygulama menüsüne ekle");
            return 0;
        }

        // Kurulum betiği: uygulama menüsüne ekle ve çık
        if (args.Contains("--install"))
        {
            try
            {
                using var icon = typeof(Program).Assembly.GetManifestResourceStream("icon256.png")!;
                var bin = DesktopIntegration.Install(icon);
                Console.WriteLine($"✓ Kuruldu: {bin}\n✓ Uygulama menüsüne eklendi (QR Okuyucu)");
                var tools = LinuxCapture.AvailableTools();
                Console.WriteLine(tools.Count > 0
                    ? $"✓ Ekran görüntüsü aracı: {string.Join(", ", tools)}"
                    : "! " + LinuxCapture.InstallHint.Replace("\n", "\n  "));
                Console.WriteLine("\nİpucu: Sistem ayarlarından bir klavye kısayoluna şu komutu bağla:\n  qr-okuyucu --select");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Kurulum başarısız: " + ex.Message);
                return 1;
            }
        }

        // Zaten çalışıyorsa işi ona devret
        var forward = args.Select(a => File.Exists(a) ? Path.GetFullPath(a) : a).ToArray();
        if (SingleInstance.TryForward(forward)) return 0;

        App.StartupArgs = forward;
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
