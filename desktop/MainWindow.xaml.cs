using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using QrOkuyucu.Services;

namespace QrOkuyucu;

public partial class MainWindow : Window
{
    private bool _allowClose;
    private bool _trayTipShown;

    public MainWindow()
    {
        InitializeComponent();

        var s = App.Current.Settings;
        ChkAutoCopy.IsChecked = s.AutoCopy;
        ChkStartup.IsChecked = s.StartWithWindows;
        SetHistory(Storage.LoadHistory());
        RegionKeyText.Text = App.Current.RegionHotkey ?? "kısayol yok";
        FullKeyText.Text = App.Current.FullHotkey ?? "kısayol yok";

        Loaded += (_, _) => { if (App.Current.HotkeyStatus.Length > 0) ShowMessage(App.Current.HotkeyStatus); };

        // Ctrl+V → panodan oku
        InputBindings.Add(new KeyBinding(new RelayCommand(() => _ = App.Current.ScanClipboardAsync()), Key.V, ModifierKeys.Control));

        Drop += OnDropFile;
        DragOver += (_, e) =>
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        };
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
                App.Current.ShowTrayTip("QR Okuyucu arka planda", $"{App.Current.RegionHotkey ?? "Tepsi ikonu"} ile istediğin an QR okuyabilirsin. Çıkmak için tepsi ikonuna sağ tıkla.");
            }
        }
        base.OnClosing(e);
    }

    // ---------- Görünüm ----------

    public void SetBusy(bool busy)
    {
        BtnRegion.IsEnabled = BtnFull.IsEnabled = BtnClipboard.IsEnabled = BtnFile.IsEnabled = !busy;
        if (busy) ShowMessage("Taranıyor…");
        else Status.Visibility = Visibility.Collapsed;
    }

    public void ShowMessage(string text)
    {
        Status.Text = text;
        Status.Visibility = Visibility.Visible;
    }

    public void ShowResults(IReadOnlyList<ResultItem> items, string source)
    {
        ResultPanel.Visibility = Visibility.Visible;
        ResultTitle.Text = items.Count switch
        {
            0 => $"QR bulunamadı  ·  {source}",
            1 => $"QR okundu  ·  {source}",
            _ => $"{items.Count} kod bulundu  ·  {source}",
        };
        EmptyText.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Results.ItemsSource = items;
    }

    public void SetHistory(List<HistoryEntry> history)
    {
        History.ItemsSource = history;
        HistoryEmpty.Visibility = history.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    // ---------- Olaylar ----------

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
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.FirstOrDefault(App.IsImagePath) is { } path)
            await App.Current.ScanFileAsync(path);
        else
            ShowMessage("Sadece resim dosyaları okunabilir.");
    }

    private void OnOpen(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string url }) App.OpenSafe(url);
    }

    private async void OnCopy(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string text } b) return;
        var original = b.Content;
        b.Content = App.TrySetClipboard(text) ? "Kopyalandı ✓" : "Kopyalanamadı";
        await Task.Delay(1400);
        b.Content = original;
    }

    private void OnHistorySelected(object sender, SelectionChangedEventArgs e)
    {
        if (History.SelectedItem is not HistoryEntry h) return;
        ShowResults([new ResultItem(h.Text, "QR", ContentParser.Parse(h.Text))], "Geçmiş");
        History.SelectedItem = null;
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
        s.StartWithWindows = ChkStartup.IsChecked == true;
        Storage.SaveSettings(s);
    }
}

internal sealed class RelayCommand(Action action) : ICommand
{
    public event EventHandler? CanExecuteChanged { add { } remove { } }
    public bool CanExecute(object? parameter) => true;
    public void Execute(object? parameter) => action();
}
