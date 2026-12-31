using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using ReDownload.Core;

namespace ReDownload;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        if (SystemMotion.IsEnabled) Styles.Add(new Motion());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var model = new MainViewModel(Settings.Load());
            void ApplyTheme() => RequestedThemeVariant = model.LightTheme ? ThemeVariant.Light : ThemeVariant.Dark;
            ApplyTheme();
            model.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.LightTheme)) ApplyTheme();
            };

            var window = new MainWindow { DataContext = model };
            desktop.MainWindow = window;

            // ReDownload.exe https://... opens with that link filled in
            if (desktop.Args is [var link, ..])
            {
                model.OpenLink(link);
                window.Opened += (_, _) => window.BringToFront();
            }

            // Starting the app again sends the link here instead of opening a second window
            _ = Program.Instance?.ListenAsync(link => Dispatcher.UIThread.Post(() =>
            {
                model.OpenLink(link);
                window.BringToFront();
            }));
        }

        base.OnFrameworkInitializationCompleted();
    }
}
