using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using ReDownload.Core;

namespace ReDownload;

// The half of the view model that deals with the pasted link: looking it up and choosing a clip
public sealed partial class MainViewModel
{
    private readonly VideoLookup _lookup;
    private CancellationTokenSource? _lookupCancel;
    private Task _lookupTask = Task.CompletedTask;
    private bool _syncingClip;
    private string? _pictureUrl;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewText), nameof(IsPictureLoading), nameof(IsTitleLoading), nameof(ShowTitle))]
    [NotifyCanExecuteChangedFor(nameof(UpdateYtDlpCommand))]
    public partial bool IsLookingUp { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDuration), nameof(ClipText))]
    public partial double DurationSeconds { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEditClip), nameof(MainText))]
    public partial bool CutVideo { get; set; }

    // The text boxes and the timeline show the same clip, so each one updates the other
    [ObservableProperty] public partial string? StartText { get; set; }
    [ObservableProperty] public partial string? EndText { get; set; }
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ClipText))] public partial double ClipStart { get; set; }
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ClipText))] public partial double ClipEnd { get; set; }

    public bool HasDuration => DurationSeconds > 0;
    public bool CanEditClip => CutVideo && CanEdit;
    public bool IsPictureLoading => IsLookingUp && LoadPictures;
    public string PreviewText =>
        !LoadPictures ? "Pictures are turned off in Settings"
        : IsLookingUp ? ""
        : "The video's picture shows up here";
    public bool IsTitleLoading => IsLookingUp && VideoTitle is null;
    public bool ShowTitle => IsLookingUp || VideoTitle is not null;
    public string ClipText => HasDuration && ClipEnd > ClipStart
        ? $"Clip is {Display(ClipEnd - ClipStart)} of {Display(DurationSeconds)}"
        : "";

    // A link that arrived during a download. It has to wait, because a download needs its own link to resume.
    [ObservableProperty] public partial string? NextLink { get; set; }

    /// <summary>Fills in a link that came from outside the window. Anything that isn't a link is ignored.</summary>
    public void OpenLink(string link)
    {
        link = link.Trim();
        if (!IsLink(link)) return;
        if (CanEdit) Url = link;
        else NextLink = link;
    }

    partial void OnStateChanged(DownloadState value)
    {
        if (value != DownloadState.Idle || NextLink is not { } link) return;
        // Later, so that Finish() still has the finished video to open
        Dispatcher.UIThread.Post(() =>
        {
            NextLink = null;
            OpenLink(link);
        });
    }

    // The toolkit calls these On...Changed methods whenever the property changes
    partial void OnUrlChanged(string oldValue, string newValue)
    {
        // Someone typing adds one character at a time, so wait until they stop. A pasted link is complete.
        var isTyping = Math.Abs(newValue.Length - oldValue.Length) <= 1;
        LookUp(isTyping ? 400 : 0);
    }

    private void LookUp(int delay = 0)
    {
        _lookupCancel?.Cancel();
        _lookupCancel = new CancellationTokenSource();
        _lookupTask = LookUpAsync(Url.Trim(), delay, _lookupCancel.Token);
    }

    private async Task LookUpAsync(string url, int delay, CancellationToken cancel)
    {
        VideoTitle = null;
        Thumbnail = null;
        _pictureUrl = null;
        SavedFile = null;
        IsDone = false;
        DurationSeconds = 0;
        StartText = EndText = null;
        SetStatus(NeedsTools ? "Get yt-dlp and ffmpeg first." : "Paste a link to start.");
        IsLookingUp = IsLink(url) && !NeedsTools;
        if (!IsLookingUp) return;

        try
        {
            SetStatus("Looking up the video…");
            await Task.Delay(delay, cancel);
            if (UpdateYtDlpCommand.ExecutionTask is { } update) await update.WaitAsync(cancel);
            var info = await _lookup.GetAsync(url, File.Exists(CookiesFile) ? CookiesFile : null, cancel);

            VideoTitle = info.Title;
            DurationSeconds = info.Duration?.TotalSeconds ?? 0;
            SyncTimeline();
            if (CanEdit) SetStatus(info.Duration is { } d ? $"Ready to download, {ClipTime.ToDisplay(d)} long." : "Ready to download.");

            _pictureUrl = info.ThumbnailUrl;
            await LoadPictureAsync(cancel);
        }
        catch (OperationCanceledException)
        {
            return; // a newer link has taken over
        }
        catch (Exception e)
        {
            if (CanEdit) SetStatus(e.Message, isError: true);
        }
        IsLookingUp = false;
    }

    private async Task LoadPictureAsync(CancellationToken cancel)
    {
        if (!LoadPictures) return;
        var picture = await ThumbnailLoader.LoadAsync(_pictureUrl, cancel);
        cancel.ThrowIfCancellationRequested(); // the link may have changed while it was loading
        if (LoadPictures) Thumbnail = picture; // and so may the setting
    }

    // Changing the setting also counts for the video that's already on screen
    partial void OnLoadPicturesChanged(bool value)
    {
        if (!value) Thumbnail = null;
        else if (_lookupCancel is { } lookup && _pictureUrl is not null) _ = LoadPictureAsync(lookup.Token);
    }

    public static bool IsLink([NotNullWhen(true)] string? text) =>
        Uri.TryCreate(text, UriKind.Absolute, out var link) && link.Scheme is ("http" or "https");

    partial void OnStartTextChanged(string? value) => SyncTimeline();
    partial void OnEndTextChanged(string? value) => SyncTimeline();

    partial void OnClipStartChanged(double value)
    {
        if (!_syncingClip) StartText = Display(value);
    }

    partial void OnClipEndChanged(double value)
    {
        if (!_syncingClip) EndText = Display(value);
    }

    /// <summary>Moves the timeline's handles to the times in the text boxes.</summary>
    private void SyncTimeline()
    {
        _syncingClip = true; // or the handles would rewrite the text while the user is typing
        if (ClipTime.TryParse(StartText, out var start)) ClipStart = start?.TotalSeconds ?? 0;
        if (ClipTime.TryParse(EndText, out var end)) ClipEnd = end?.TotalSeconds ?? DurationSeconds;
        _syncingClip = false;
    }

    private static string Display(double seconds) => ClipTime.ToDisplay(TimeSpan.FromSeconds(seconds));
}
