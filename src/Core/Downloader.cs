namespace ReDownload.Core;

/// <summary>Runs one download at a time. This is the only class the window's code talks to.</summary>
public sealed class Downloader(YtDlp ytDlp)
{
    private readonly HashSet<string> _unfinished = [];
    private string? _converting;

    /// <summary>
    /// Runs until yt-dlp is done. Cancelling keeps the unfinished files, so running the same
    /// options again continues where it stopped. <see cref="DeleteUnfinishedAsync"/> removes them.
    /// </summary>
    /// <returns>True if yt-dlp succeeded.</returns>
    public async Task<bool> DownloadAsync(
        DownloadOptions options, IProgress<DownloadEvent> events, CancellationToken cancel)
    {
        _converting = null;
        int exitCode;
        try
        {
            exitCode = await ytDlp.RunAsync(CommandBuilder.Build(options), OnLine, cancel);
        }
        catch (OperationCanceledException) when (_converting is { } half)
        {
            // yt-dlp would take a half-converted file for a finished one and never continue it
            await Cleanup.TryAsync(() => File.Delete(half));
            throw;
        }
        _unfinished.Clear(); // only a stopped download has files to continue or delete
        return exitCode == 0;

        void OnLine(string line)
        {
            var e = OutputParser.Parse(line);
            if (e is DownloadEvent.FileStarted started)
            {
                _unfinished.Add(started.Path);
                _converting = started.IsConverted ? started.Path : null;
            }
            if (e is DownloadEvent.FileFinished) // this video is complete
            {
                _unfinished.Clear();
                _converting = null;
            }
            events.Report(e);
        }
    }

    /// <summary>Deletes what a stopped download left behind.</summary>
    public async Task DeleteUnfinishedAsync()
    {
        foreach (var path in _unfinished)
            foreach (var file in FindFiles(path))
                await Cleanup.TryAsync(() => File.Delete(file));
        _unfinished.Clear();
    }

    /// <summary>Finds video.mp4 and the files yt-dlp makes along the way, such as video.mp4.part.</summary>
    private static List<string> FindFiles(string path)
    {
        var folder = Path.GetDirectoryName(path);
        if (!Directory.Exists(folder)) return [];

        var name = Path.GetFileName(path);
        var temp = Path.GetFileNameWithoutExtension(path) + ".temp" + Path.GetExtension(path);
        return Directory.EnumerateFiles(folder)
            .Where(file => Path.GetFileName(file) is var f
                && (f == name || f == temp || f == name + ".ytdl"
                    || f.StartsWith(name + ".part", StringComparison.Ordinal)))
            .ToList();
    }
}
