using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using QrOkuyucu.Core;
using QrOkuyucu.Services;
using QrOkuyucu.Views;
using WinForms = System.Windows.Forms;

namespace QrOkuyucu;

public partial class App : Application
{
    private const string MutexName = "QrOkuyucu_SingleInstance_v1";
    private const string ShowEventName = "QrOkuyucu_ShowWindow_v1";

    private Mutex? _mutex;
    private EventWaitHandle? _showEvent;
    private WinForms.NotifyIcon? _tray;
    private HotkeyManager? _hotkeys;
    private MainWindow? _main;
    private bool _busy;

    public static new App Current => (App)Application.Current;
    public Settings Settings { get; private set; } = new();
    public string HotkeyStatus { get; private set; } = "";

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Tek örnek: ikinci açılış ilk pencereyi öne getirir
        _mutex = new Mutex(true, MutexName, out bool isFirst);
        if (!isFirst)
        {
            try { EventWaitHandle.OpenExisting(ShowEventName).Set(); } catch { }
            Shutdown();
            return;
        }
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        ThreadPool.RegisterWaitForSingleObject(_showEvent, (_, _) => Dispatcher.Invoke(ShowMain), null, -1, false);

        Settings = Storage.LoadSettings();
        SetupHotkeys();
        _main = new MainWindow();
        SetupTray();

        var file = e.Args.FirstOrDefault(a => !a.StartsWith("--") && System.IO.File.Exists(a) && IsImagePath(a));
        if (file is not null) _ = ScanFileAsync(file);              // "Birlikte aç" / sürükle-exe
        else if (e.Args.Contains("--select")) _ = ScanRegionAsync(); // masaüstü kısayolu vb. için
        else if (!e.Args.Contains("--tray")) ShowMain();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkeys?.Dispose();
        if (_tray is not null) { _tray.Visible = false; _tray.Dispose(); }
        _mutex?.Dispose();
        base.OnExit(e);
    }

    // ---------- Tepsi + kısayollar ----------

    private void SetupTray()
    {
        var iconStream = GetResourceStream(new Uri("pack://application:,,,/Assets/app.ico")).Stream;
        var menu = new WinForms.ContextMenuStrip();
        menu.Items.Add("Alan seç" + (RegionHotkey is null ? "" : $"  ({RegionHotkey})"), null, async (_, _) => await ScanRegionAsync());
        menu.Items.Add("Tüm ekranı tara" + (FullHotkey is null ? "" : $"  ({FullHotkey})"), null, async (_, _) => await ScanFullScreenAsync());
        menu.Items.Add("Panodan oku", null, async (_, _) => await ScanClipboardAsync());
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add("Pencereyi aç", null, (_, _) => ShowMain());
        menu.Items.Add("Çıkış", null, (_, _) => ExitApp());

        _tray = new WinForms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(iconStream),
            Text = "QR Okuyucu",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _tray.MouseClick += (_, e) => { if (e.Button == WinForms.MouseButtons.Left) ShowMain(); };
        _tray.BalloonTipClicked += (_, _) => ShowMain();
    }

    private void SetupHotkeys()
    {
        _hotkeys = new HotkeyManager();
        const uint WS = Native.MOD_WIN | Native.MOD_SHIFT, WA = Native.MOD_WIN | Native.MOD_ALT, CS = Native.MOD_CONTROL | Native.MOD_SHIFT;

        // Tercih edilen kısayol başka uygulamada kayıtlıysa sıradaki denenir
        RegionHotkey = RegisterFirst(() => _ = ScanRegionAsync(),
            (WS, Key.Q, "Win+Shift+Q"), (WA, Key.Q, "Win+Alt+Q"), (CS, Key.F8, "Ctrl+Shift+F8"));
        FullHotkey = RegisterFirst(() => _ = ScanFullScreenAsync(),
            (WS, Key.A, "Win+Shift+A"), (WA, Key.A, "Win+Alt+A"), (WS, Key.W, "Win+Shift+W"), (CS, Key.F9, "Ctrl+Shift+F9"));

        HotkeyStatus = RegionHotkey is null || FullHotkey is null
            ? "Bazı kısayollar başka uygulamalarca kullanıldığı için atanamadı; düğmeleri veya tepsi menüsünü kullanın."
            : "";
    }

    private string? RegisterFirst(Action action, params (uint Mods, Key Key, string Text)[] candidates)
    {
        foreach (var c in candidates)
            if (_hotkeys!.Register(c.Mods, c.Key, action)) return c.Text;
        return null;
    }

    public string? RegionHotkey { get; private set; }
    public string? FullHotkey { get; private set; }

    public void ShowMain()
    {
        if (_main is null) return;
        _main.Show();
        if (_main.WindowState == WindowState.Minimized) _main.WindowState = WindowState.Normal;
        _main.Activate();
        _main.Topmost = true; _main.Topmost = false; // öne getir
    }

    public void ShowTrayTip(string title, string text)
        => _tray?.ShowBalloonTip(3000, title, text, WinForms.ToolTipIcon.Info);

    public void ExitApp()
    {
        _main?.AllowClose();
        Shutdown();
    }

    // ---------- Tarama ----------

    public async Task ScanRegionAsync()
    {
        if (_busy) return;
        _busy = true;
        try
        {
            var frame = await CaptureWithoutOurWindowAsync();
            var sel = await SelectionOverlay.SelectAsync(frame);
            if (sel.Cancelled) { RestoreMainIfWasVisible(); return; }
            var target = sel.Rect is { } r ? frame.Crop(r.X, r.Y, r.Width, r.Height) : frame;
            await DecodeAndShowAsync(target, sel.Rect is null ? "Tüm ekran" : "Seçili alan");
        }
        catch (Exception ex) { ShowError(ex); }
        finally { _busy = false; }
    }

    public async Task ScanFullScreenAsync()
    {
        if (_busy) return;
        _busy = true;
        try
        {
            var frame = await CaptureWithoutOurWindowAsync();
            await DecodeAndShowAsync(frame, "Tüm ekran");
        }
        catch (Exception ex) { ShowError(ex); }
        finally { _busy = false; }
    }

    public async Task ScanClipboardAsync()
    {
        if (_busy) return;
        _busy = true;
        try
        {
            Frame? frame = null;
            if (Clipboard.ContainsImage() && Clipboard.GetImage() is { } img)
                frame = FrameImaging.FromBitmapSource(img);
            else if (Clipboard.ContainsFileDropList())
            {
                var path = Clipboard.GetFileDropList().Cast<string>().FirstOrDefault(IsImagePath);
                if (path is not null) frame = FrameImaging.FromFile(path);
            }

            if (frame is null)
            {
                ShowMain();
                _main!.ShowMessage("Panoda resim yok. Win+Shift+S ile ekran görüntüsü alıp tekrar deneyin.");
                return;
            }
            await DecodeAndShowAsync(frame, "Pano");
        }
        catch (Exception ex) { ShowError(ex); }
        finally { _busy = false; }
    }

    public async Task ScanFileAsync(string path)
    {
        if (_busy) return;
        _busy = true;
        try { await DecodeAndShowAsync(FrameImaging.FromFile(path), System.IO.Path.GetFileName(path)); }
        catch { ShowMain(); _main!.ShowMessage("Bu dosya resim olarak açılamadı."); }
        finally { _busy = false; }
    }

    public static bool IsImagePath(string p) =>
        new[] { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff", ".webp", ".ico", ".jfif" }
            .Contains(System.IO.Path.GetExtension(p).ToLowerInvariant());

    private bool _mainWasVisible;

    /// <summary>Kendi penceremiz görüntüde çıkmasın diye önce gizle, sonra ekranı yakala.</summary>
    private async Task<Frame> CaptureWithoutOurWindowAsync()
    {
        _mainWasVisible = _main is { IsVisible: true, WindowState: not WindowState.Minimized };
        if (_mainWasVisible)
        {
            _main!.Hide();
            await Task.Delay(180); // DWM'in pencereyi ekrandan kaldırması için
        }
        return await Task.Run(ScreenCapture.CaptureVirtualScreen);
    }

    private void RestoreMainIfWasVisible()
    {
        if (_mainWasVisible) ShowMain();
    }

    private async Task DecodeAndShowAsync(Frame frame, string source)
    {
        ShowMain();
        _main!.SetBusy(true);
        IReadOnlyList<DecodedCode> codes;
        try { codes = await Task.Run(() => QrDecoder.Decode(frame)); }
        finally { _main.SetBusy(false); }

        var items = codes.Select(c => new ResultItem(c.Text, c.Format, ContentParser.Parse(c.Text))).ToList();
        _main.ShowResults(items, source);

        if (items.Count > 0)
        {
            _main.SetHistory(Storage.AddToHistory(items.Select(i => (i.Text, i.Label)), source));
            if (Settings.AutoCopy && items.Count == 1 && TrySetClipboard(items[0].Text))
                _main.ShowMessage("Sonuç panoya kopyalandı.");
        }
    }

    public static bool TrySetClipboard(string text)
    {
        // Pano başka bir uygulama tarafından kilitliyse birkaç kez dene
        for (int i = 0; i < 5; i++)
        {
            try { Clipboard.SetDataObject(text, true); return true; }
            catch (COMException) { Thread.Sleep(40); }
        }
        return false;
    }

    public static void OpenSafe(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return;
        if (uri.Scheme is not ("http" or "https" or "mailto" or "tel")) return;
        Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
    }

    private void ShowError(Exception ex)
    {
        ShowMain();
        _main?.ShowMessage("Hata: " + ex.Message);
    }
}
