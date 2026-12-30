using System.Globalization;

namespace ReDownload.Core;

/// <summary>Asks yt-dlp about a link without downloading it.</summary>
public sealed class VideoLookup(YtDlp ytDlp)
{
    private const string Mark = "@@info|";

    /// <exception cref="InvalidOperationException">yt-dlp couldn't read the link. The message says why.</exception>
    public async Task<VideoInfo> GetAsync(string url, string? cookiesFile, CancellationToken cancel)
    {
        VideoInfo? info = null;
        string? error = null;

        // yt-dlp writes to the cookies file when it's done. A lookup is often stopped early, and
        // stopping it in the middle of that could damage the file, so it gets a copy.
        var cookies = cookiesFile is null ? null : Path.GetTempFileName();
        try
        {
            if (cookies is not null) File.Copy(cookiesFile!, cookies, overwrite: true);

            List<string> args =
            [
                "--encoding", "utf-8",
                "--force-ipv4",
                "--playlist-items", "1", // a post can hold several videos, and the first is enough
                "--print", $"{Mark}%(duration)s|%(thumbnail)s|%(title)s", // --print doesn't download
            ];
            if (cookies is not null) args.AddRange(["--cookies", cookies]);
            args.AddRange(["--", url]);

            await ytDlp.RunAsync(args, OnLine, cancel);
        }
        finally
        {
            if (cookies is not null) await Cleanup.TryAsync(() => File.Delete(cookies));
        }

        return info ?? throw new InvalidOperationException(
            error is null ? "Couldn't find a video at that link." : ErrorText.Explain(error));

        void OnLine(string line)
        {
            if (line.StartsWith("ERROR: ")) error = line["ERROR: ".Length..];
            if (!line.StartsWith(Mark)) return;

            var parts = line[Mark.Length..].Split('|', 3);
            TimeSpan? duration =
                double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) && seconds > 0
                    ? TimeSpan.FromSeconds(seconds)
                    : null;
            info = new VideoInfo(parts[2], duration, parts[1] == "NA" ? null : parts[1]);
        }
    }
}
