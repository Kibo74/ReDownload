using System.Globalization;
using System.Text.RegularExpressions;

namespace ReDownload.Core;

/// <summary>Turns one line of yt-dlp output into an event.</summary>
public static partial class OutputParser
{
    // Our own markers, so these lines can't be confused with yt-dlp's normal messages
    private const string TitleMark = "@@title|";
    private const string ProgressMark = "@@progress|";
    private const string FinishedMark = "@@finished|";

    /// <summary>The yt-dlp options that make it print the lines this class understands.</summary>
    public static readonly string[] Arguments =
    [
        "--encoding", "utf-8",
        "--newline",
        // --print turns on quiet mode, so progress and messages have to be turned back on
        "--print", $"before_dl:{TitleMark}%(duration)s|%(title)s",
        "--print", $"after_move:{FinishedMark}%(filepath)s",
        "--progress", "--no-quiet",
        "--progress-template",
        $"download:{ProgressMark}%(progress.downloaded_bytes)s|%(progress.total_bytes)s" +
        "|%(progress.total_bytes_estimate)s|%(progress.speed)s|%(progress.eta)s",
    ];

    public static DownloadEvent Parse(string line)
    {
        if (line.StartsWith(ProgressMark)) return ParseProgress(line[ProgressMark.Length..]);
        if (line.StartsWith(TitleMark)) return ParseTitle(line[TitleMark.Length..]);
        if (line.StartsWith(FinishedMark)) return new DownloadEvent.FileFinished(line[FinishedMark.Length..]);
        if (line.StartsWith("ERROR: ")) return new DownloadEvent.Error(line["ERROR: ".Length..]);
        if (WrongOption().Match(line) is { Success: true } wrong)
            return new DownloadEvent.Error(wrong.Groups["message"].Value);
        if (line.StartsWith('[') && line.Contains("Retrying")) return new DownloadEvent.Retrying();

        var file = NewFile().Match(line);
        if (file.Success) 
            return new DownloadEvent.FileStarted(file.Groups["path"].Value, IsConverted: file.Groups["converter"].Success);

        var clip = ClipPosition().Match(line);
        if (clip.Success && TimeSpan.TryParse(clip.Groups["time"].Value, CultureInfo.InvariantCulture, out var position))
            return new DownloadEvent.ClipProgress(position);

        return new DownloadEvent.Log(line);
    }

    private static DownloadEvent ParseTitle(string values)
    {
        // duration | title. The title comes last because it can contain "|" itself.
        var parts = values.Split('|', 2);
        return new DownloadEvent.Title(parts[^1],
            ToNumber(parts[0]) is { } seconds ? TimeSpan.FromSeconds(seconds) : null);
    }

    private static DownloadEvent ParseProgress(string values)
    {
        // downloaded | total | estimated total | speed | seconds left. Unknown values are "NA".
        var parts = values.Split('|').Select(ToNumber).ToArray();
        if (parts is not [var downloaded, var total, var estimate, var speed, var eta])
            return new DownloadEvent.Log(values);

        var percent = downloaded / (total ?? estimate) * 100;
        return new DownloadEvent.Progress(
            percent is { } p && double.IsFinite(p) ? Math.Clamp(p, 0, 100) : null,
            speed,
            eta is { } seconds ? TimeSpan.FromSeconds(seconds) : null);
    }

    private static double? ToNumber(string text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;

    // [download] Destination: C:\video.mp4
    // [Merger] Merging formats into "C:\video.mp4"
    // [ExtractAudio] Destination: C:\video.mp3
    // [VideoRemuxer] Remuxing video from webm to mkv; Destination: C:\video.mkv
    [GeneratedRegex("""^(\[download\] Destination: (?<path>.+)|\[Merger\] Merging formats into "(?<path>.+)"|(?<converter>\[\w+\]) (.+; )?Destination: (?<path>.+))$""")]
    private static partial Regex NewFile();

    // yt-dlp.exe: error: no such option: --example
    [GeneratedRegex(@"^yt-dlp\S*: error: (?<message>.+)$")]
    private static partial Regex WrongOption();

    // ffmpeg, which downloads clips: size=   29690kB time=00:00:29.98 bitrate=8110.0kbits/s
    [GeneratedRegex(@"size=.* time=(?<time>\d\d:\d\d:\d\d)")]
    private static partial Regex ClipPosition();
}
