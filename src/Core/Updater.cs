using System.Text.RegularExpressions;

namespace ReDownload.Core;

/// <summary>Lets yt-dlp replace itself with the newest version from its GitHub page.</summary>
public sealed partial class Updater(YtDlp ytDlp)
{
    /// <returns>What happened, in a sentence for the user.</returns>
    /// <exception cref="InvalidOperationException">The update failed. The message says why.</exception>
    public async Task<string> UpdateAsync(IProgress<string> log)
    {
        string? result = null, error = null;
        // Not cancellable, so yt-dlp is never stopped while it's replacing its own file
        var exitCode = await ytDlp.RunAsync(["--encoding", "utf-8", "--update"], OnLine, CancellationToken.None);

        if (exitCode != 0 || result is null)
            throw new InvalidOperationException(
                error is null ? "The update failed. The log has details." : ErrorText.Explain(error));
        return result;

        void OnLine(string line)
        {
            log.Report(line);
            if (line.StartsWith("ERROR: ")) error = line["ERROR: ".Length..];
            if (UpToDate().Match(line) is { Success: true } same) result = $"You have the newest version, {same.Groups["version"]}.";
            if (Updated().Match(line) is { Success: true } newer) result = $"Updated to {newer.Groups["version"]}.";
        }
    }

    // yt-dlp is up to date (stable@2026.12.12 from yt-dlp/yt-dlp)
    [GeneratedRegex(@"^yt-dlp is up to date \(\S*@(?<version>[\d.]+)")]
    private static partial Regex UpToDate();

    // Updated yt-dlp to stable@2026.12.12 from yt-dlp/yt-dlp
    [GeneratedRegex(@"^Updated yt-dlp to \S*@(?<version>[\d.]+)")]
    private static partial Regex Updated();
}
