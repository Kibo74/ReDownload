using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace ReDownload;

/// <summary>Only what needs the window itself: the clipboard, file pickers, scrolling and closing.</summary>
public partial class MainWindow : Window
{
    private bool _closing;

    public MainWindow()
    {
        InitializeComponent();
        Opened += (_, _) =>
        {
            UrlBox.Focus();
            Model.CloseRequested += Close;
            // Keeps the newest log line in view
            Model.Log.CollectionChanged += (_, _) =>
            {
                if (Model.Log.Count > 0) LogList.ScrollIntoView(Model.Log.Count - 1);
            };
        };
    }

    private MainViewModel Model => (MainViewModel)DataContext!;

    public void BringToFront()
    {
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        // Windows can refuse to give a program the keyboard when another one is in use.
        // Being the topmost window for a moment still puts it where you can see it.
        Topmost = true;
        Topmost = false;
    }

    private async void OnPaste(object? sender, RoutedEventArgs e)
    {
        if (Clipboard is not null && await Clipboard.TryGetTextAsync() is { } text)
        {
            Model.Url = text.Trim();
            // The icon turns into a check mark for a moment
            PasteIcon.Classes.Add("on");
            await Task.Delay(1200);
            PasteIcon.Classes.Remove("on");
        }
    }

    private async void OnBrowseFolder(object? sender, RoutedEventArgs e)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new() { Title = "Save videos to" });
        if (folders.FirstOrDefault()?.TryGetLocalPath() is { } path) Model.OutputFolder = path;
    }

    private async void OnBrowseCookies(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new() { Title = "Choose cookies.txt" });
        if (files.FirstOrDefault()?.TryGetLocalPath() is { } path) Model.CookiesFile = path;
    }

    // Closing stops yt-dlp first and deletes the files of a running or paused download
    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        Model.SaveSettings();
        if (Model is { State: DownloadState.Idle, IsLookingUp: false, IsGettingTools: false }) return;

        e.Cancel = true; // stay open until the cleanup is done
        if (_closing) return;
        _closing = true;
        await Model.ShutDownAsync();
        Close();
    }
}
