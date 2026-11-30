using Avalonia;
using Avalonia.Controls;
using Path = Avalonia.Controls.Shapes.Path;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using QrOkuyucu.Core;
using QrOkuyucu.Linux.Services;

namespace QrOkuyucu.Linux;

public partial class MainWindow : Window
{
    private readonly Settings _settings = Storage.LoadSettings();
    private readonly DispatcherTimer _snackTimer = new();
    private bool _busy;

    public MainWindow()
    {
        InitializeComponent();
        ChkAutoCopy.IsChecked = _settings.AutoCopy;
        SetHistory(Storage.LoadHistory());
        BtnInstall.IsVisible = OperatingSystem.IsLinux() && !DesktopIntegration.IsInstalled;
        if (DesktopIntegration.IsInstalled) CommandText.Text = "qr-okuyucu --select";
        else if (Environment.ProcessPath is { } p) CommandText.Text = $"\"{p}\" --select";

        _snackTimer.Tick += (_, _) => { _snackTimer.Stop(); if (!_busy) Snack.Opacity = 0; };

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.V && e.KeyModifiers.HasFlag(KeyModifiers.Control)) _ = ScanClipboardAsync();
        };

        AddHandler(DragDrop.DragEnterEvent, (_, e) => { if (e.Data.Contains(DataFormats.Files)) DropOverlay.IsVisible = true; });
        AddHandler(DragDrop.DragLeaveEvent, (_, _) => DropOverlay.IsVisible = false);
        AddHandler(DragDrop.DropEvent, OnDrop);
    }

    /// <summary>Başlangıç ve sonraki çalıştırmaların argümanları.</summary>
    public void HandleArgs(string[] args)
    {
        var file = args.FirstOrDefault(a => !a.StartsWith("--") && File.Exists(a));
        if (file is not null) { BringToFront(); _ = ScanFileAsync(file); }
        else if (args.Contains("--select")) _ = CaptureAsync(CaptureMode.Region);
        else if (args.Contains("--full")) _ = CaptureAsync(CaptureMode.Full);
        else if (args.Contains("--show")) BringToFront();
    }

    private void BringToFront()
    {
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Show();
        Activate();
    }

    // ---------- Tarama ----------

    private async Task CaptureAsync(CaptureMode mode)
    {
        if (_busy) return;
        if (!OperatingSystem.IsLinux())
        {
            ShowMessage("Ekran yakalama Linux sürümünde gnome-screenshot, spectacle, grim veya maim ile yapılır.", warn: true);
            return;
        }

        // Kendi penceremiz görüntüde çıkmasın
        bool wasVisible = IsVisible && WindowState != WindowState.Minimized;
        if (wasVisible) { WindowState = WindowState.Minimized; await Task.Delay(350); }

        CaptureResult r;
        try { r = await LinuxCapture.CaptureAsync(mode); }
        finally { BringToFront(); }

        if (r.Cancelled) return;
        if (r.Error is not null || r.Path is null)
        {
            ShowEmpty("Ekran görüntüsü alınamadı", r.Error ?? "Bilinmeyen hata");
            return;
        }

        try
        {
            var frame = ImageLoader.Load(r.Path);
            if (frame is null) { ShowMessage("Ekran görüntüsü okunamadı.", warn: true); return; }
            await DecodeAndShowAsync(frame, mode == CaptureMode.Region ? "Seçili alan" : "Tüm ekran", notify: !wasVisible);
        }
        finally { try { File.Delete(r.Path); } catch { } }
    }

    private async Task ScanClipboardAsync()
    {
        if (_busy) return;
        byte[]? png = OperatingSystem.IsLinux() ? await LinuxCapture.ReadClipboardImageAsync() : null;
        if (png is null)
        {
            ShowMessage(OperatingSystem.IsLinux() && !LinuxCapture.HasClipboardTool
                ? "Panodan resim okumak için wl-clipboard (Wayland) veya xclip (X11) kur."
                : "Panoda resim yok. Önce bir ekran görüntüsünü panoya kopyala.", warn: true);
            return;
        }
        var frame = ImageLoader.Load(png);
        if (frame is null) { ShowMessage("Panodaki resim açılamadı.", warn: true); return; }
        await DecodeAndShowAsync(frame, "Pano");
    }

    private async Task ScanFileAsync(string path)
    {
        if (_busy) return;
        var frame = await Task.Run(() => ImageLoader.Load(path));
        if (frame is null) { ShowMessage("Bu dosya resim olarak açılamadı.", warn: true); return; }
        await DecodeAndShowAsync(frame, System.IO.Path.GetFileName(path));
    }

    private async Task DecodeAndShowAsync(Frame frame, string source, bool notify = false)
    {
        SetBusy(true);
        IReadOnlyList<DecodedCode> codes;
        try { codes = await Task.Run(() => QrDecoder.Decode(frame)); }
        finally { SetBusy(false); }

        var items = codes.Select(c => new ResultVm(c.Text, c.Format, ContentParser.Parse(c.Text))).ToList();
        ShowResults(items, source);

        if (items.Count == 0)
        {
            if (notify) LinuxCapture.Notify("QR bulunamadı", "Daha sıkı bir alan seçip tekrar dene.");
            return;
        }

        SetHistory(Storage.AddToHistory(items.Select(i => (i.Text, i.Label)), source));
        if (_settings.AutoCopy && items.Count == 1 && await CopyAsync(items[0].Text))
            ShowMessage("Sonuç panoya kopyalandı");
        if (notify) LinuxCapture.Notify(items.Count == 1 ? $"QR okundu · {items[0].Label}" : $"{items.Count} kod bulundu", items[0].Text);
    }

    // ---------- Görünüm ----------

    private void SetBusy(bool busy)
    {
        _busy = busy;
        BtnRegion.IsEnabled = BtnFull.IsEnabled = BtnClipboard.IsEnabled = BtnFile.IsEnabled = !busy;
        if (busy) ShowSnack("Taranıyor…", spinner: true, warn: false, autoHide: false);
        else Snack.Opacity = 0;
    }

    private void ShowMessage(string text, bool warn = false) => ShowSnack(text, false, warn, true);

    private void ShowSnack(string text, bool spinner, bool warn, bool autoHide)
    {
        SnackText.Text = text;
        SnackSpinner.IsVisible = spinner;
        SnackIcon.IsVisible = !spinner;
        SnackIcon.Data = (Geometry)this.FindResource(warn ? "Icon.alert" : "Icon.check")!;
        SnackIcon.Stroke = warn ? new SolidColorBrush(Color.Parse("#FBBF24")) : (IBrush)this.FindResource("Accent")!;
        Snack.Opacity = 1;
        _snackTimer.Stop();
        if (autoHide)
        {
            _snackTimer.Interval = TimeSpan.FromSeconds(Math.Clamp(text.Length / 18.0, 2.6, 6));
            _snackTimer.Start();
        }
    }

    private void ShowResults(IReadOnlyList<ResultVm> items, string source)
    {
        ResultSection.IsVisible = true;
        ResultTitle.Text = items.Count switch { 0 => "SONUÇ", 1 => "OKUNAN QR", _ => $"{items.Count} KOD BULUNDU" };
        ResultSource.Text = source;
        EmptyTitle.Text = "QR kod bulunamadı";
        EmptyBody.Text = "QR'ın etrafına daha sıkı bir kutu çizmeyi dene. Görüntü çok küçükse yakınlaştırıp tekrar tara.";
        EmptyCard.IsVisible = items.Count == 0;
        Results.ItemsSource = items;
        MainScroll.Offset = new Vector(0, 0);
    }

    private void ShowEmpty(string title, string body)
    {
        ResultSection.IsVisible = true;
        ResultTitle.Text = "SONUÇ";
        ResultSource.Text = "Ekran";
        EmptyTitle.Text = title;
        EmptyBody.Text = body;
        EmptyCard.IsVisible = true;
        Results.ItemsSource = null;
    }

    private void SetHistory(List<HistoryEntry> history)
    {
        History.ItemsSource = history.Select(h => new HistoryVm(h)).ToList();
        HistoryCount.Text = history.Count.ToString();
        HistoryEmpty.IsVisible = history.Count == 0;
        BtnClear.IsVisible = history.Count > 0;
    }

    private async Task<bool> CopyAsync(string text)
    {
        try
        {
            if (Clipboard is null) return false;
            await Clipboard.SetTextAsync(text);
            return true;
        }
        catch { return false; }
    }

    // ---------- Olaylar ----------

    private async void OnRegion(object? sender, RoutedEventArgs e) => await CaptureAsync(CaptureMode.Region);
    private async void OnFull(object? sender, RoutedEventArgs e) => await CaptureAsync(CaptureMode.Full);
    private async void OnClipboard(object? sender, RoutedEventArgs e) => await ScanClipboardAsync();

    private async void OnFile(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "QR içeren resmi seç",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Resimler") { Patterns = ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp", "*.gif"] }, FilePickerFileTypes.All],
        });
        if (files.Count > 0 && files[0].TryGetLocalPath() is { } path) await ScanFileAsync(path);
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        DropOverlay.IsVisible = false;
        var path = e.Data.GetFiles()?.Select(f => f.TryGetLocalPath()).FirstOrDefault(p => p is not null && ImageLoader.IsImagePath(p));
        if (path is not null) await ScanFileAsync(path);
        else ShowMessage("Sadece resim dosyaları okunabilir.", warn: true);
    }

    private void OnOpen(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string url }) LinuxCapture.OpenUrl(url);
    }

    private async void OnCopy(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string text, Content: StackPanel sp } b) return;
        var icon = (Path)sp.Children[0];
        var label = (TextBlock)sp.Children[1];
        var (oldIcon, oldText) = (icon.Data, label.Text);
        bool ok = await CopyAsync(text);
        icon.Data = (Geometry)this.FindResource(ok ? "Icon.check" : "Icon.alert")!;
        label.Text = ok ? "Kopyalandı" : "Kopyalanamadı";
        b.IsHitTestVisible = false;
        await Task.Delay(1400);
        (icon.Data, label.Text) = (oldIcon, oldText);
        b.IsHitTestVisible = true;
    }

    private async void OnCopyIcon(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (sender is Button { Tag: string text })
            ShowMessage(await CopyAsync(text) ? "Panoya kopyalandı" : "Pano şu an kullanılamıyor", warn: false);
    }

    private async void OnCopyCommand(object? sender, RoutedEventArgs e)
    {
        if (await CopyAsync(CommandText.Text ?? "")) ShowMessage("Komut kopyalandı");
    }

    private void OnHistoryClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: HistoryVm h })
            ShowResults([new ResultVm(h.Text, "Geçmiş", ContentParser.Parse(h.Text))], "Geçmişten");
    }

    private void OnClearHistory(object? sender, RoutedEventArgs e)
    {
        Storage.ClearHistory();
        SetHistory([]);
    }

    private void OnSettingChanged(object? sender, RoutedEventArgs e)
    {
        _settings.AutoCopy = ChkAutoCopy.IsChecked == true;
        Storage.SaveSettings(_settings);
    }

    private void OnInstall(object? sender, RoutedEventArgs e)
    {
        try
        {
            using var icon = typeof(Program).Assembly.GetManifestResourceStream("icon256.png")!;
            DesktopIntegration.Install(icon);
            BtnInstall.IsVisible = false;
            CommandText.Text = "qr-okuyucu --select";
            ShowMessage("Uygulama menüsüne eklendi. Artık 'qr-okuyucu' komutu da çalışır.");
        }
        catch (Exception ex) { ShowMessage("Eklenemedi: " + ex.Message, warn: true); }
    }
}
