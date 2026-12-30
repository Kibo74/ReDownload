namespace ReDownload.Core;

public sealed record DownloadOptions
{
    public required string Url { get; init; }
    public required string OutputFolder { get; init; }
    public string? CookiesFile { get; init; }
    public Quality Quality { get; init; } = Quality.Best;
    /// <summary>Only used when <see cref="Quality"/> is Custom.</summary>
    public CustomQuality Custom { get; init; } = new();

    public TimeSpan? Start { get; init; }
    public TimeSpan? End { get; init; }
    /// <summary>Cut at exactly these times. Slower, because ffmpeg has to re-encode the clip.</summary>
    public bool ExactCut { get; init; }

    public bool IsClip => Start is not null || End is not null;
}