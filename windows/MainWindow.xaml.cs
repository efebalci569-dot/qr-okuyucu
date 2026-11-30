using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Microsoft.Win32;
using QrOkuyucu.Core;
using QrOkuyucu.Services;

namespace QrOkuyucu;

public partial class MainWindow : Window
{
    private bool _allowClose;
    private bool _trayTipShown;
    private bool _busy;
    private readonly System.Windows.Threading.DispatcherTimer _snackTimer = new() { Interval = TimeSpan.FromSeconds(3.2) };

    public MainWindow()
    {
        InitializeComponent();

        var s = App.Current.Settings;
        ChkAutoCopy.IsChecked = s.AutoCopy;
        ChkStartup.IsChecked = s.StartWithOs;
        SetHistory(Storage.LoadHistory());

        BuildKeycaps(RegionKeys, App.Current.RegionHotkey);
        FullKeyText.Text = App.Current.FullHotkey ?? "kısayol atanamadı";
        EmptyHint.Text = App.Current.RegionHotkey is { } k ? $"{k} ile istediğin an tara" : "Alan seç ile başla";

        SourceInitialized += (_, _) => ApplyWindowFrame();
        StateChanged += (_, _) => RootGrid.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
        Loaded += (_, _) => { if (App.Current.HotkeyStatus.Length > 0) ShowMessage(App.Current.HotkeyStatus, warn: true); };

        // Ctrl+V → panodan oku
        InputBindings.Add(new KeyBinding(new RelayCommand(() => _ = App.Current.ScanClipboardAsync()), Key.V, ModifierKeys.Control));

        // Sürükle-bırak
        DragEnter += (_, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) DropOverlay.Visibility = Visibility.Visible; };
        DragLeave += (_, e) =>
        {
            // Alt öğeler arasında gezinirken de DragLeave gelir; gerçekten pencereden çıkıldı mı?
            var p = e.GetPosition(this);
            if (p.X <= 0 || p.Y <= 0 || p.X >= ActualWidth || p.Y >= ActualHeight) DropOverlay.Visibility = Visibility.Collapsed;
        };
        DragOver += (_, e) =>
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        };
        Drop += OnDropFile;

        _snackTimer.Tick += (_, _) => { _snackTimer.Stop(); if (!_busy) HideSnack(); };
    }

    /// <summary>Windows 11: koyu başlık, yuvarlak köşe, ince kenarlık rengi.</summary>
    private void ApplyWindowFrame()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        int dark = 1, round = 2, border = 0x0040271C; // COLORREF 0x00BBGGRR (#1C2740)
        Native.DwmSetWindowAttribute(hwnd, Native.DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
        Native.DwmSetWindowAttribute(hwnd, Native.DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));
        Native.DwmSetWindowAttribute(hwnd, Native.DWMWA_BORDER_COLOR, ref border, sizeof(int));
    }

    private static void BuildKeycaps(Panel panel, string? hotkey)
    {
        panel.Children.Clear();
        if (hotkey is null) return;
        foreach (var key in hotkey.Split('+'))
        {
            panel.Children.Add(new Border
            {
                Style = (Style)Application.Current.Resources["KeycapOnAccent"],
                Child = new TextBlock { Text = key, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White },
            });
        }
    }

    public void AllowClose() => _allowClose = true;

    protected override void OnClosing(CancelEventArgs e)
    {
        // Kapat düğmesi uygulamayı kapatmaz, tepside çalışmaya devam eder
        if (!_allowClose)
        {
            e.Cancel = true;
            Hide();
            if (!_trayTipShown)
            {
                _trayTipShown = true;
                App.Current.ShowTrayTip("QR Okuyucu arka planda",
                    $"{App.Current.RegionHotkey ?? "Tepsi ikonu"} ile istediğin an QR okuyabilirsin. Çıkmak için tepsi ikonuna sağ tıkla.");
            }
        }
        base.OnClosing(e);
    }

    // ---------- Görünüm ----------

    public void SetBusy(bool busy)
    {
        _busy = busy;
        BtnRegion.IsEnabled = BtnFull.IsEnabled = BtnClipboard.IsEnabled = BtnFile.IsEnabled = !busy;
        if (busy) ShowSnack("Taranıyor…", spinner: true, warn: false, autoHide: false);
        else HideSnack();
    }

    public void ShowMessage(string text, bool warn = false) => ShowSnack(text, spinner: false, warn, autoHide: true);

    private void ShowSnack(string text, bool spinner, bool warn, bool autoHide)
    {
        SnackText.Text = text;
        SnackSpinner.Visibility = spinner ? Visibility.Visible : Visibility.Collapsed;
        SnackIcon.Visibility = spinner ? Visibility.Collapsed : Visibility.Visible;
        SnackIcon.Data = (Geometry)FindResource(warn ? "Icon.alert" : "Icon.check");
        SnackIcon.Stroke = warn ? new SolidColorBrush(Color.FromRgb(0xFB, 0xBF, 0x24)) : (Brush)FindResource("Accent");

        if (spinner)
            SpinAngle.BeginAnimation(RotateTransform.AngleProperty,
                new DoubleAnimation(0, 360, TimeSpan.FromSeconds(0.8)) { RepeatBehavior = RepeatBehavior.Forever });

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        Snack.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(180)));
        SnackY.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease });

        _snackTimer.Stop();
        if (autoHide)
        {
            _snackTimer.Interval = TimeSpan.FromSeconds(Math.Clamp(text.Length / 18.0, 2.6, 6));
            _snackTimer.Start();
        }
    }

    private void HideSnack()
    {
        Snack.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(220)));
        SnackY.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(8, TimeSpan.FromMilliseconds(220)));
        SpinAngle.BeginAnimation(RotateTransform.AngleProperty, null);
    }

    public void ShowResults(IReadOnlyList<ResultItem> items, string source)
    {
        ResultSection.Visibility = Visibility.Visible;
        ResultTitle.Text = items.Count switch
        {
            0 => "SONUÇ",
            1 => "OKUNAN QR",
            _ => $"{items.Count} KOD BULUNDU",
        };
        ResultSource.Text = source;
        EmptyCard.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Results.ItemsSource = items;
        MainScroll.ScrollToTop();
    }

    public void SetHistory(List<HistoryEntry> history)
    {
        History.ItemsSource = history.Select(h => new HistoryItem(h)).ToList();
        HistoryCount.Text = history.Count.ToString();
        HistoryEmpty.Visibility = history.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        BtnClear.Visibility = history.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    // ---------- Olaylar ----------

    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private async void OnRegion(object sender, RoutedEventArgs e) => await App.Current.ScanRegionAsync();
    private async void OnFull(object sender, RoutedEventArgs e) => await App.Current.ScanFullScreenAsync();
    private async void OnClipboard(object sender, RoutedEventArgs e) => await App.Current.ScanClipboardAsync();

    private async void OnFile(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "QR içeren resmi seç",
            Filter = "Resimler|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.webp;*.jfif;*.ico|Tüm dosyalar|*.*",
        };
        if (dlg.ShowDialog(this) == true) await App.Current.ScanFileAsync(dlg.FileName);
    }

    private async void OnDropFile(object sender, DragEventArgs e)
    {
        DropOverlay.Visibility = Visibility.Collapsed;
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.FirstOrDefault(App.IsImagePath) is { } path)
            await App.Current.ScanFileAsync(path);
        else
            ShowMessage("Sadece resim dosyaları okunabilir.", warn: true);
    }

    private void OnOpen(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string url }) App.OpenSafe(url);
    }

    /// <summary>"Kopyala" düğmesi: metni ve ikonu kısa süre "Kopyalandı ✓" yapar.</summary>
    private async void OnCopy(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string text, Content: StackPanel sp } b) return;
        var icon = (Path)sp.Children[0];
        var label = (TextBlock)sp.Children[1];
        var (oldIcon, oldText) = (icon.Data, label.Text);

        bool ok = App.TrySetClipboard(text);
        icon.Data = (Geometry)FindResource(ok ? "Icon.check" : "Icon.alert");
        label.Text = ok ? "Kopyalandı" : "Kopyalanamadı";
        b.IsHitTestVisible = false;
        await Task.Delay(1400);
        (icon.Data, label.Text) = (oldIcon, oldText);
        b.IsHitTestVisible = true;
    }

    private void OnCopyIcon(object sender, RoutedEventArgs e)
    {
        e.Handled = true; // dıştaki geçmiş satırı tıklanmasın
        if (sender is Button { Tag: string text })
            ShowMessage(App.TrySetClipboard(text) ? "Panoya kopyalandı" : "Pano şu an kullanılamıyor", warn: false);
    }

    private void OnHistoryClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: HistoryItem h }) return;
        ShowResults([new ResultItem(h.Text, "Geçmiş", ContentParser.Parse(h.Text))], "Geçmişten");
    }

    private void OnClearHistory(object sender, RoutedEventArgs e)
    {
        Storage.ClearHistory();
        SetHistory([]);
    }

    private void OnSettingChanged(object sender, RoutedEventArgs e)
    {
        var s = App.Current.Settings;
        s.AutoCopy = ChkAutoCopy.IsChecked == true;
        s.StartWithOs = ChkStartup.IsChecked == true;
        Storage.SaveSettings(s);
        Autostart.Apply(s.StartWithOs);
    }
}

internal sealed class RelayCommand(Action action) : ICommand
{
    public event EventHandler? CanExecuteChanged { add { } remove { } }
    public bool CanExecute(object? parameter) => true;
    public void Execute(object? parameter) => action();
}
