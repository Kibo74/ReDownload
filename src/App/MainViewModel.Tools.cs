using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReDownload.Core;

namespace ReDownload;

// The part of the view model that gets yt-dlp and ffmpeg, and keeps yt-dlp up to date
public sealed partial class MainViewModel
{
    private readonly ToolDownloader _toolDownloader;
    private readonly Updater _updater;

    /// <summary>True on a new computer, until yt-dlp and ffmpeg are in the tools folder.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DownloadCommand), nameof(MainActionCommand), nameof(UpdateYtDlpCommand))]
    public partial bool NeedsTools { get; set; }

    [ObservableProperty] public partial bool IsGettingTools { get; set; }
    [ObservableProperty] public partial double ToolsPercent { get; set; }
    [ObservableProperty] public partial string? ToolsText { get; set; }
    [ObservableProperty] public partial bool IsToolsError { get; set; }

    [RelayCommand(IncludeCancelCommand = true)]
    private async Task GetToolsAsync(CancellationToken cancel)
    {
        IsGettingTools = true;
        IsToolsError = false;
        ToolsPercent = 0;
        ToolsText = "Connecting to GitHub…";
        try
        {
            await _toolDownloader.DownloadAsync(new Progress<ToolProgress>(ShowProgress), cancel);
            NeedsTools = false;
            LookUp(); // a link may have been waiting for this
        }
        catch (OperationCanceledException)
        {
            ToolsText = null;
        }
        catch (Exception e)
        {
            ToolsText = e.Message;
            IsToolsError = true;
        }
        IsGettingTools = false;

        void ShowProgress(ToolProgress progress)
        {
            if (!IsGettingTools) return; // reports can arrive a moment after the end
            ToolsPercent = progress.Percent;
            ToolsText = progress.Percent < 100 ? $"Downloading {progress.Tool}, {progress.Percent:0}%" : $"Checking {progress.Tool}…";
        }
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DownloadCommand), nameof(MainActionCommand))]
    public partial bool IsUpdating { get; set; }

    [ObservableProperty] public partial string UpdateText { get; set; } = "Try this when a site stops working.";
    [ObservableProperty] public partial bool IsUpdateError { get; set; }

    [RelayCommand(CanExecute = nameof(CanUpdate))]
    private async Task UpdateYtDlpAsync()
    {
        IsUpdating = true;
        IsUpdateError = false;
        UpdateText = "Updating…";
        try
        {
            UpdateText = await _updater.UpdateAsync(new Progress<string>(Log.Add));
        }
        catch (Exception e)
        {
            UpdateText = e.Message;
            IsUpdateError = true;
        }
        IsUpdating = false;
    }

    // yt-dlp can't be replaced while it's working
    private bool CanUpdate() => State == DownloadState.Idle && !IsLookingUp && !NeedsTools;
}
