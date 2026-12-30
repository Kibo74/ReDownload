using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewText))]
    public partial bool IsLookingUp { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDuration), nameof(ClipText))]
    public partial double DurationSeconds { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEditClip), nameof(DownloadText))]
    public partial bool CutVideo { get; set; }

    // The text boxes and the timeline show the same clip, so each one updates the other
    [ObservableProperty] public partial string? StartText { get; set; }
    [ObservableProperty] public partial string? EndText { get; set; }
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ClipText))] public partial double ClipStart { get; set; }
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ClipText))] public partial double ClipEnd { get; set; }

    public bool HasDuration => DurationSeconds > 0;
    public bool CanEditClip => CutVideo && CanEdit;
    public string PreviewText => IsLookingUp ? "Looking up the video…" : "The video's picture shows up here";
    public string ClipText => HasDuration && ClipEnd > ClipStart
        ? $"Clip is {Display(ClipEnd - ClipStart)} of {Display(DurationSeconds)}"
        : "";

    // The toolkit calls these On...Changed methods whenever the property changes
    partial void OnUrlChanged(string value)
    {
        _lookupCancel?.Cancel();
        _lookupCancel = new CancellationTokenSource();
        _lookupTask = LookUpAsync(value.Trim(), _lookupCancel.Token);
    }

    private async Task LookUpAsync(string url, CancellationToken cancel)
    {
        VideoTitle = null;
        Thumbnail = null;
        SavedFile = null;
        DurationSeconds = 0;
        StartText = EndText = null;
        SetStatus("Paste a link to start.");
        IsLookingUp = IsLink(url);
        if (!IsLookingUp) return;

        try
        {
            SetStatus("Looking up the video…");
            await Task.Delay(400, cancel); // wait until the user stops typing
            var info = await _lookup.GetAsync(url, File.Exists(CookiesFile) ? CookiesFile : null, cancel);

            VideoTitle = info.Title;
            DurationSeconds = info.Duration?.TotalSeconds ?? 0;
            SyncTimeline();
            if (CanEdit) SetStatus(info.Duration is { } d ? $"Ready to download, {ClipTime.ToDisplay(d)} long." : "Ready to download.");

            var thumbnail = await ThumbnailLoader.LoadAsync(info.ThumbnailUrl, cancel);
            cancel.ThrowIfCancellationRequested();
            Thumbnail = thumbnail;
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

    private static bool IsLink(string text) =>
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
