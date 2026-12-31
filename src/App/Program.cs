using Avalonia;
using System;
using System.Linq;

namespace ReDownload;

class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        // Chrome starts the app like this to hand over a link. That start never shows a window.
        if (BrowserBridge.IsStartedByBrowser(args))
        {
            BrowserBridge.Run(args[0]);
            return;
        }

        using var instance = new SingleInstance();
        if (!instance.IsFirst)
        {
            SingleInstance.Send(args.FirstOrDefault() ?? "");
            return;
        }

        if (OperatingSystem.IsWindows()) BrowserConnection.Register();
        Instance = instance;
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    /// <summary>Null in the designer, which doesn't run Main.</summary>
    public static SingleInstance? Instance { get; private set; }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .LogToTrace();
}
