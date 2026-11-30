using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using QrOkuyucu.Services;
using QrOkuyucu.Core;
using Frame = QrOkuyucu.Core.Frame;

namespace QrOkuyucu.Views;

/// <summary>Seçim sonucu: Cancelled ya da Rect (null = tüm ekran), frame pikselinde.</summary>
public sealed record Selection(bool Cancelled, Int32Rect? Rect);

/// <summary>Dondurulmuş ekran görüntüsünün üstünde sürükleyerek alan seçme.</summary>
public partial class SelectionOverlay : Window
{
    private readonly Frame _frame;
    private readonly TaskCompletionSource<Selection> _tcs = new();
    private Point? _start;

    private SelectionOverlay(Frame frame)
    {
        InitializeComponent();
        _frame = frame;
        Shot.Source = frame.ToBitmapSource();

        // Kaba konum; gerçek fiziksel konum SourceInitialized'da SetWindowPos ile verilir
        Left = frame.OriginX; Top = frame.OriginY; Width = frame.Width; Height = frame.Height;

        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(hwnd)!.AddHook(WndProc);
            PlaceOverVirtualScreen();
        };
        Loaded += (_, _) =>
        {
            PlaceOverVirtualScreen(); UpdateDim(null); Activate(); Focus();
            UpdateGuides(Mouse.GetPosition(Layer));
            var p = Mouse.GetPosition(Layer);
            Canvas.SetLeft(Hint, p.X + 20); Canvas.SetTop(Hint, p.Y + 24);
        };
        SizeChanged += (_, _) => UpdateDim(null);

        Layer.MouseLeftButtonDown += OnDown;
        Layer.MouseMove += OnMove;
        Layer.MouseLeftButtonUp += OnUp;
        Layer.MouseRightButtonUp += (_, _) => Finish(new Selection(true, null));
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Finish(new Selection(true, null)); };
        Deactivated += (_, _) => { if (_start is null) Finish(new Selection(true, null)); };
    }

    public static Task<Selection> SelectAsync(Frame frame)
    {
        var w = new SelectionOverlay(frame);
        w.Show();
        Native.SetForegroundWindow(new WindowInteropHelper(w).Handle);
        return w._tcs.Task;
    }

    private void PlaceOverVirtualScreen()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        Native.SetWindowPos(hwnd, Native.HWND_TOPMOST, _frame.OriginX, _frame.OriginY, _frame.Width, _frame.Height, Native.SWP_SHOWWINDOW);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        // Farklı DPI'lı monitörlere yayılan pencerede WPF'in boyutu değiştirmesini engelle
        if (msg == Native.WM_DPICHANGED) handled = true;
        return IntPtr.Zero;
    }

    private void OnDown(object sender, MouseButtonEventArgs e)
    {
        // WPF'in fare konumu pencere yeni etkinleştiyse eski kalabiliyor; tuşa basıldığı andaki
        // ekran konumunu doğrudan bu mesajdan al (GetMessagePos: imzalı 16 bit x/y)
        uint pos = Native.GetMessagePos();
        _start = Layer.PointFromScreen(new Point((short)(pos & 0xFFFF), (short)(pos >> 16)));
        Layer.CaptureMouse();
        Hint.Visibility = Visibility.Collapsed;
        SelRect.Visibility = SizeTag.Visibility = Brackets.Visibility = Visibility.Visible;
        UpdateSelection(_start.Value);
    }

    private void OnMove(object sender, MouseEventArgs e)
    {
        var p = e.GetPosition(Layer);
        UpdateGuides(p);
        if (_start is null)
        {
            // İpucu imleci takip etsin (çoklu monitörde hep görünür olsun)
            Canvas.SetLeft(Hint, p.X + 20);
            Canvas.SetTop(Hint, p.Y + 24);
            return;
        }
        UpdateSelection(p);
    }

    private void UpdateGuides(Point p)
    {
        GuideH.X1 = 0; GuideH.X2 = Layer.ActualWidth; GuideH.Y1 = GuideH.Y2 = Math.Round(p.Y) + 0.5;
        GuideV.Y1 = 0; GuideV.Y2 = Layer.ActualHeight; GuideV.X1 = GuideV.X2 = Math.Round(p.X) + 0.5;
    }

    private void OnUp(object sender, MouseButtonEventArgs e)
    {
        if (_start is null) return;
        Layer.ReleaseMouseCapture();
        var a = ToFramePixel(_start.Value);
        var b = ToFramePixel(e.GetPosition(Layer));
        int x = Math.Min(a.X, b.X), y = Math.Min(a.Y, b.Y);
        int w = Math.Abs(a.X - b.X), h = Math.Abs(a.Y - b.Y);
        Finish(w < 8 || h < 8 ? new Selection(false, null) : new Selection(false, new Int32Rect(x, y, w, h)));
    }

    private void UpdateSelection(Point p)
    {
        var r = new Rect(_start!.Value, p);
        Canvas.SetLeft(SelRect, r.X); Canvas.SetTop(SelRect, r.Y);
        SelRect.Width = r.Width; SelRect.Height = r.Height;
        UpdateDim(r);
        Brackets.Data = BracketGeometry(r);

        var a = ToFramePixel(r.TopLeft); var b = ToFramePixel(r.BottomRight);
        SizeText.Text = $"{Math.Abs(b.X - a.X)} × {Math.Abs(b.Y - a.Y)}";
        Canvas.SetLeft(SizeTag, r.X);
        Canvas.SetTop(SizeTag, r.Y >= 30 ? r.Y - 30 : r.Bottom + 8);
    }

    /// <summary>Seçimin dört köşesinde L biçimli parlak çerçeveler.</summary>
    private static Geometry BracketGeometry(Rect r)
    {
        double len = Math.Clamp(Math.Min(r.Width, r.Height) / 4, 4, 22);
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            void L(Point a, Point corner, Point b)
            {
                c.BeginFigure(a, false, false);
                c.PolyLineTo([corner, b], true, true);
            }
            L(new(r.Left, r.Top + len), r.TopLeft, new(r.Left + len, r.Top));
            L(new(r.Right - len, r.Top), r.TopRight, new(r.Right, r.Top + len));
            L(new(r.Right, r.Bottom - len), r.BottomRight, new(r.Right - len, r.Bottom));
            L(new(r.Left + len, r.Bottom), r.BottomLeft, new(r.Left, r.Bottom - len));
        }
        g.Freeze();
        return g;
    }

    private void UpdateDim(Rect? hole)
    {
        Geometry full = new RectangleGeometry(new Rect(0, 0, Math.Max(1, Layer.ActualWidth), Math.Max(1, Layer.ActualHeight)));
        Dim.Data = hole is { } h
            ? new CombinedGeometry(GeometryCombineMode.Exclude, full, new RectangleGeometry(h))
            : full;
    }

    /// <summary>WPF koordinatı → fiziksel ekran pikseli → frame pikseli.</summary>
    private (int X, int Y) ToFramePixel(Point p)
    {
        var s = Layer.PointToScreen(p);
        return ((int)Math.Round(s.X) - _frame.OriginX, (int)Math.Round(s.Y) - _frame.OriginY);
    }

    private void Finish(Selection result)
    {
        if (_tcs.Task.IsCompleted) return;
        _tcs.TrySetResult(result);
        Close();
    }
}
