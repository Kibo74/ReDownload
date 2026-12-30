namespace ReDownload.Core;

/// <summary>What yt-dlp knows about a link before downloading it. Not every site gives everything.</summary>
public sealed record VideoInfo(string Title, TimeSpan? Duration, string? ThumbnailUrl);
