using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using QrOkuyucu.Linux.Services;

namespace QrOkuyucu.Linux;

public partial class App : Application
{
    public static string[] StartupArgs { get; set; } = [];

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var main = new MainWindow();
            desktop.MainWindow = main;

            // Sonraki çalıştırmalar (kısayol vb.) argümanlarını buraya gönderir
            SingleInstance.Listen(args => Dispatcher.UIThread.Post(() => main.HandleArgs(args)));
            main.Opened += (_, _) => main.HandleArgs(StartupArgs);
        }
        base.OnFrameworkInitializationCompleted();
    }
}
