namespace ReDownload.Core;

/// <summary>Something that happened during a download.</summary>
public abstract record DownloadEvent
{
    public sealed record Title(string Text, TimeSpan? Duration) : DownloadEvent;
    public sealed record Progress(double? Percent, double? BytesPerSecond, TimeSpan? Remaining) : DownloadEvent;
    /// <summary>How much of a clip ffmpeg has written. It doesn't report a percentage.</summary>
    public sealed record ClipProgress(TimeSpan Position) : DownloadEvent;
    public sealed record Retrying : DownloadEvent;
    public sealed record FileStarted(string Path, bool IsConverted) : DownloadEvent;
    public sealed record FileFinished(string Path) : DownloadEvent;
    public sealed record Error(string Message) : DownloadEvent;
    /// <summary>Any other line, only useful in a log.</summary>
    public sealed record Log(string Line) : DownloadEvent;
}
