using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReDownload.Core;

namespace ReDownload;

/// <summary>The window's state and actions. It knows nothing about buttons or text boxes.</summary>
public sealed partial class MainViewModel : ObservableObject
{
    private static readonly string Tools = Path.Combine(AppContext.BaseDirectory, "tools");
    private static readonly string DefaultCookiesFile = Path.Combine(Tools, "cookies.txt");
    private static readonly string DefaultOutputFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "ReDownload");

    private readonly Downloader _downloader;
    private readonly Updater _updater;
    private DownloadOptions? _current;
    private TimeSpan? _clipLength;
    private string? _error;
    private long _startedAt;

    public MainViewModel(Settings settings)
    {
        var ytDlp = new YtDlp(Path.Combine(Tools, "yt-dlp.exe"));
        _downloader = new Downloader(ytDlp);
        _lookup = new VideoLookup(ytDlp);
        _updater = new Updater(ytDlp);

        Quality = QualityChoice.All.First(choice => choice.Value == settings.Quality);
        Resolution = CustomChoice.Find(CustomChoice.Resolutions, settings.Custom.Resolution);
        Codec = CustomChoice.Find(CustomChoice.Codecs, settings.Custom.Codec);
        FileType = CustomChoice.Find(CustomChoice.FileTypes, settings.Custom.FileType);
        ExtraOptionsText = settings.Custom.Extra;
        ExactCut = settings.ExactCut;
        OpenWhenDone = settings.OpenWhenDone;
        CloseWhenDone = settings.CloseWhenDone;
        LoadPictures = settings.LoadPictures;
        LightTheme = settings.LightTheme;
        OutputFolder = settings.OutputFolder ?? DefaultOutputFolder;
        CookiesFile = settings.CookiesFile ?? DefaultCookiesFile;
    }

    // What the user fills in
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DownloadCommand), nameof(MainActionCommand))]
    public partial string Url { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCustom))]
    public partial QualityChoice Quality { get; set; }

    public bool IsCustom => Quality.Value == Core.Quality.Custom;
    [ObservableProperty] public partial CustomChoice Resolution { get; set; }
    [ObservableProperty] public partial CustomChoice Codec { get; set; }
    [ObservableProperty] public partial CustomChoice FileType { get; set; }
    [ObservableProperty] public partial string? ExtraOptionsText { get; set; }

    [ObservableProperty] public partial bool ExactCut { get; set; }
    [ObservableProperty] public partial bool OpenWhenDone { get; set; }
    [ObservableProperty] public partial bool CloseWhenDone { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewText), nameof(IsPictureLoading))]
    public partial bool LoadPictures { get; set; }
    [ObservableProperty] public partial bool LightTheme { get; set; }
    [ObservableProperty] public partial string OutputFolder { get; set; }
    [ObservableProperty] public partial string CookiesFile { get; set; }

    /// <summary>Asks the window to close. The view model can't do it, because it doesn't know the window.</summary>
    public event Action? CloseRequested;

    // What the window shows
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEdit), nameof(CanEditClip), nameof(IsRunning), nameof(MainText))]
    [NotifyCanExecuteChangedFor(nameof(DownloadCommand), nameof(MainActionCommand), nameof(CancelCommand), nameof(UpdateYtDlpCommand))]
    public partial DownloadState State { get; set; }

    // The link and options stay locked while paused, because resuming needs the same ones
    public bool CanEdit => State == DownloadState.Idle;
    public bool IsRunning => State == DownloadState.Running;

    // The big button stays the same button and only changes what it does
    public string MainText => State switch
    {
        DownloadState.Running => "Pause",
        DownloadState.Paused => "Resume",
        _ => CutVideo ? "Download clip" : "Download",
    };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsTitleLoading), nameof(ShowTitle))]
    public partial string? VideoTitle { get; set; }

    [ObservableProperty] public partial Bitmap? Thumbnail { get; set; }
    [ObservableProperty] public partial string Status { get; set; } = "Paste a link to start.";
    [ObservableProperty] public partial bool IsError { get; set; }
    [ObservableProperty] public partial bool IsDone { get; set; }
    [ObservableProperty] public partial double Percent { get; set; }
    [ObservableProperty] public partial bool IsIndeterminate { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ShowFileCommand))]
    public partial string? SavedFile { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LogText))]
    public partial bool ShowLog { get; set; }

    public string LogText => ShowLog ? "Hide log" : "Show log";
    public ObservableCollection<string> Log { get; } = [];

    [RelayCommand]
    private void ToggleLog() => ShowLog = !ShowLog;

    // Starts a new download, or continues a paused one
    [RelayCommand(CanExecute = nameof(CanDownload))]
    private async Task DownloadAsync(CancellationToken cancel)
    {
        var resuming = State == DownloadState.Paused;
        var options = resuming ? _current : ReadOptions();
        if (options is null) return;

        if (!resuming)
        {
            SaveSettings();
            _current = options;
            _clipLength = options.End - (options.Start ?? TimeSpan.Zero);
            Log.Clear();
            SavedFile = null;
            Percent = 0;
        }

        _error = null;
        IsDone = false;
        _startedAt = Environment.TickCount64;
        IsIndeterminate = true;
        SetStatus(resuming ? "Resuming…" : "Getting video info…");
        State = DownloadState.Running;
        try
        {
            // Created on the UI thread, so OnEvent always runs on the UI thread
            var events = new Progress<DownloadEvent>(OnEvent);
            if (await _downloader.DownloadAsync(options, events, cancel))
            {
                Percent = 100;
                SetStatus("Done.");
                IsDone = true;
                State = DownloadState.Idle;
                Finish();
            }
            else
            {
                Percent = 0;
                SetStatus(_error is null ? "The download failed. The log has details." : ErrorText.Explain(_error), isError: true);
                State = DownloadState.Idle;
            }
        }
        catch (OperationCanceledException)
        {
            SetStatus($"Paused at {Percent:0}%.");
            State = DownloadState.Paused;
        }
        catch (Exception e)
        {
            SetStatus($"Couldn't run yt-dlp: {e.Message}", isError: true);
            State = DownloadState.Idle;
        }
        finally
        {
            IsIndeterminate = false;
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
    private bool CanUpdate() => State == DownloadState.Idle && !IsLookingUp;

    /// <summary>Does what the user picked in Settings for a finished download.</summary>
    private void Finish()
    {
        // If the video can't be opened, the window stays so the user can read why
        var opened = !OpenWhenDone || SavedFile is null || TryOpen(SavedFile);
        if (CloseWhenDone && opened && NextLink is null) CloseRequested?.Invoke();
    }

    // Stopping yt-dlp leaves its unfinished files, and that's all a pause needs
    private void Pause() => DownloadCommand.Cancel();

    // The big button: download, pause or resume
    [RelayCommand(CanExecute = nameof(CanDoMainAction))]
    private void MainAction()
    {
        if (State != DownloadState.Running) DownloadCommand.Execute(null);
        // Ignore the second half of a double-click on Download
        else if (Environment.TickCount64 - _startedAt > 500) Pause();
    }

    /// <summary>Stops everything before the window closes.</summary>
    public async Task ShutDownAsync()
    {
        NextLink = null;
        _lookupCancel?.Cancel();
        await _lookupTask;
        IsLookingUp = false;
        await CancelAsync();
    }

    /// <summary>Stops the download if it's running, then deletes its unfinished files.</summary>
    [RelayCommand(CanExecute = nameof(CanCancel))]
    public async Task CancelAsync()
    {
        DownloadCommand.Cancel();
        if (DownloadCommand.ExecutionTask is { } download) await download;
        if (State != DownloadState.Paused) return; // it finished just before we stopped it

        await _downloader.DeleteUnfinishedAsync();
        Percent = 0;
        SetStatus("Cancelled.");
        State = DownloadState.Idle;
    }

    /// <summary>Checks what the user filled in. If something is wrong, it says so and returns null.</summary>
    private DownloadOptions? ReadOptions()
    {
        string? problem = null;
        if (!IsLink(Url.Trim()))
            problem = "That doesn't look like a link. It should start with https://";

        TimeSpan? start = null, end = null;
        if (CutVideo)
        {
            if (!ClipTime.TryParse(StartText, out start) || !ClipTime.TryParse(EndText, out end))
                problem ??= "Write clip times like 1:30 or 1:02:03.";
            else if (start is null && end is null)
                problem ??= "Fill in a start time, an end time or both.";
            else if (end <= (start ?? TimeSpan.Zero))
                problem ??= "The end time has to be after the start time.";
        }

        if (IsCustom && !ExtraOptions.TrySplit(ExtraOptionsText, out _))
            problem ??= "The extra options have a quote that is never closed.";

        if (problem is not null)
        {
            SetStatus(problem, isError: true);
            return null;
        }

        return new DownloadOptions
        {
            Url = Url.Trim(),
            OutputFolder = OutputFolder.Trim(),
            CookiesFile = File.Exists(CookiesFile) ? CookiesFile : null,
            Quality = Quality.Value,
            Custom = ReadCustom(),
            Start = start,
            End = end,
            ExactCut = ExactCut,
        };
    }

    private CustomQuality ReadCustom() => new()
    {
        Resolution = Resolution.Value,
        Codec = Codec.Value,
        FileType = FileType.Value,
        Extra = ExtraOptionsText,
    };

    public void SaveSettings() => new Settings
    {
        Quality = Quality.Value,
        Custom = ReadCustom(),
        ExactCut = ExactCut,
        OpenWhenDone = OpenWhenDone,
        CloseWhenDone = CloseWhenDone,
        LoadPictures = LoadPictures,
        LightTheme = LightTheme,
        // Defaults are saved as null, so they stay right if the app is moved
        OutputFolder = OutputFolder == DefaultOutputFolder ? null : OutputFolder,
        CookiesFile = CookiesFile == DefaultCookiesFile ? null : CookiesFile,
    }.Save();

    private bool CanDownload() => State != DownloadState.Running && !IsUpdating && !string.IsNullOrWhiteSpace(Url);
    // ffmpeg downloads clips and can't continue a half-finished one
    private bool CanPause() => State == DownloadState.Running && _current is { IsClip: false };
    private bool CanDoMainAction() => State == DownloadState.Running ? CanPause() : CanDownload();
    private bool CanCancel() => State != DownloadState.Idle;

    [RelayCommand]
    private void OpenFolder()
    {
        try
        {
            Directory.CreateDirectory(OutputFolder);
        }
        catch (Exception e)
        {
            SetStatus($"Couldn't open the folder: {e.Message}", isError: true);
            return;
        }
        TryOpen(OutputFolder);
    }

    // Opens a file or folder with whatever Windows uses for it
    private bool TryOpen(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Exception e)
        {
            Log.Add(e.Message);
            SetStatus($"Couldn't open {Path.GetFileName(path)}. The log says why.", isError: true);
            return false;
        }
    }

    // Opens Explorer with the file selected
    [RelayCommand(CanExecute = nameof(CanShowFile))]
    private void ShowFile() => Process.Start("explorer.exe", $"/select,\"{SavedFile}\"").Dispose();

    private bool CanShowFile() => SavedFile is not null;

    private void OnEvent(DownloadEvent e)
    {
        switch (e)
        {
            case DownloadEvent.Title title:
                VideoTitle = title.Text;
                // The clip can't be longer than what's left of the video
                if (_current is { IsClip: true } options && title.Duration is { } duration)
                {
                    var end = options.End is { } wanted && wanted < duration ? wanted : duration;
                    _clipLength = end - (options.Start ?? TimeSpan.Zero);
                }
                break;
            case DownloadEvent.Progress p:
                IsIndeterminate = p.Percent is null;
                Percent = p.Percent ?? 0;
                SetStatus(Describe(p));
                break;
            case DownloadEvent.ClipProgress clip:
                IsIndeterminate = _clipLength is null;
                Percent = clip.Position / _clipLength * 100 ?? 0;
                SetStatus(_clipLength is { } length
                    ? $"Downloading clip: {ClipTime.ToDisplay(clip.Position)} of {ClipTime.ToDisplay(length)}"
                    : $"Downloading clip: {ClipTime.ToDisplay(clip.Position)} so far");
                break;
            case DownloadEvent.Retrying:
                SetStatus("Connection problem, trying again…");
                break;
            case DownloadEvent.Error error:
                _error = error.Message;
                Log.Add($"Error: {error.Message}");
                break;
            case DownloadEvent.FileStarted file:
                Log.Add($"Writing {file.Path}");
                break;
            case DownloadEvent.FileFinished file:
                SavedFile = file.Path;
                Log.Add($"Saved {file.Path}");
                break;
            case DownloadEvent.Log log:
                // ffmpeg prints a line for every small piece of a clip, which would bury the rest
                if (!log.Line.Contains("] Opening '")) Log.Add(log.Line);
                break;
        }
    }

    private static string Describe(DownloadEvent.Progress p)
    {
        var text = $"{p.Percent:0}%";
        if (p.BytesPerSecond is { } speed) text += $", {speed / 1_000_000:0.0} MB/s";
        if (p.Remaining is { } remaining) text += $", {ClipTime.ToDisplay(remaining)} left";
        return text;
    }

    private void SetStatus(string text, bool isError = false)
    {
        Status = text;
        IsError = isError;
    }
}
