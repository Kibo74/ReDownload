namespace ReDownload.Core;

public enum Quality { Best, P1080, Custom, AudioOnly }

/// <summary>The choices behind "Custom". Null means "no preference".</summary>
public sealed record CustomQuality
{
    public string? Resolution { get; init; }
    public string? Codec { get; init; }
    public string? FileType { get; init; }
    /// <summary>Any other yt-dlp options, as you would type them in a terminal.</summary>
    public string? Extra { get; init; }
}
