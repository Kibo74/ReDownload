using System.Globalization;

namespace ReDownload.Core;

/// <summary>Reads and writes times such as 90, 1:30, 1:02:03 or 1:30.5.</summary>
public static class ClipTime
{
    /// <returns>False if the text isn't a time. Empty text is fine and gives null.</returns>
    public static bool TryParse(string? text, out TimeSpan? time)
    {
        time = null;
        if (string.IsNullOrWhiteSpace(text)) return true;

        var parts = text.Trim().Split(':');
        if (parts.Length > 3) return false;

        double seconds = 0;
        foreach (var part in parts)
        {
            if (!double.TryParse(part, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
                return false;
            seconds = seconds * 60 + value;
        }

        if (seconds > TimeSpan.FromDays(7).TotalSeconds) return false;
        time = TimeSpan.FromSeconds(seconds);
        return true;
    }

    /// <summary>For the screen: 1:30 or 1:02:03</summary>
    public static string ToDisplay(TimeSpan time) =>
        time.ToString(time.TotalHours >= 1 ? @"h\:mm\:ss" : @"m\:ss", CultureInfo.InvariantCulture);

    /// <summary>Seconds for yt-dlp, with a dot whatever the PC's language is: 90.5</summary>
    public static string ToSeconds(TimeSpan time) =>
        time.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture);

    /// <summary>For file names, where ':' isn't allowed: 0h01m30s</summary>
    public static string ToFileName(TimeSpan time) =>
        time.ToString(time.Milliseconds == 0 ? @"h\hmm\mss\s" : @"h\hmm\mss\.fff\s", CultureInfo.InvariantCulture);
}
