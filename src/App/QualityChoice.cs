using System.Linq;
using ReDownload.Core;

namespace ReDownload;

/// <summary>A quality and the name shown for it. The list uses ToString for the text.</summary>
public sealed record QualityChoice(Quality Value, string Name)
{
    public static QualityChoice[] All { get; } =
    [
        new(Quality.Best, "Best"),
        new(Quality.P1080, "1080p"),
        new(Quality.Custom, "Custom"),
        new(Quality.AudioOnly, "MP3"),
    ];

    public override string ToString() => Name;
}

/// <summary>One line in a Custom dropdown. The value is what yt-dlp calls it.</summary>
public sealed record CustomChoice(string? Value, string Name)
{
    private static readonly CustomChoice Any = new(null, "Any");

    public static CustomChoice[] Resolutions { get; } =
    [
        Any, new("2160", "4K"), new("1440", "1440p"), new("1080", "1080p"),
        new("720", "720p"), new("480", "480p"), new("360", "360p"),
    ];

    public static CustomChoice[] Codecs { get; } =
        [Any, new("h264", "H.264"), new("h265", "H.265"), new("vp9", "VP9"), new("av01", "AV1")];

    public static CustomChoice[] FileTypes { get; } = [Any, new("mp4", "MP4"), new("mkv", "MKV")];

    /// <summary>Finds a saved value in a list, or "Any" if it's not there.</summary>
    public static CustomChoice Find(CustomChoice[] choices, string? value) =>
        choices.FirstOrDefault(choice => choice.Value == value) ?? Any;

    public override string ToString() => Name;
}
