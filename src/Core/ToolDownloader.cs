using System.IO.Compression;
using System.Net.Sockets;
using System.Security.Cryptography;

namespace ReDownload.Core;

/// <summary>Which tool is being downloaded, and how much of it is there.</summary>
public sealed record ToolProgress(string Tool, double Percent);

/// <summary>Gets yt-dlp and ffmpeg from their official GitHub pages into the tools folder.</summary>
public sealed class ToolDownloader(string folder, HttpClient http)
{
    private const string YtDlpPage = "https://github.com/yt-dlp/yt-dlp/releases/latest/download/";
    private const string YtDlpFile = "yt-dlp.exe";

    // The yt-dlp project's own ffmpeg builds. "shared" is less than half the size, because
    // ffmpeg.exe and ffprobe.exe share the same .dll files.
    private const string FfmpegPage = "https://github.com/yt-dlp/FFmpeg-Builds/releases/download/latest/";
    private const string FfmpegFile = "ffmpeg-master-latest-win64-gpl-shared.zip";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    public bool IsNeeded => NeedsYtDlp || NeedsFfmpeg;
    private bool NeedsYtDlp => !Has(YtDlpFile);
    private bool NeedsFfmpeg => !Has("ffmpeg.exe") || !Has("ffprobe.exe");

    /// <summary>Downloads only what's missing. A tool appears in the folder once it's complete and checked.</summary>
    /// <exception cref="InvalidOperationException">It didn't work. The message says why.</exception>
    public async Task DownloadAsync(IProgress<ToolProgress> progress, CancellationToken cancel)
    {
        // Inside the tools folder, so a finished file only has to be moved, not copied
        var temp = Path.Combine(folder, "download");
        try
        {
            Directory.CreateDirectory(temp);
            if (NeedsYtDlp)
            {
                var exe = await GetAsync("yt-dlp", YtDlpPage, YtDlpFile, "SHA2-256SUMS", temp, progress, cancel);
                File.Move(exe, Path.Combine(folder, YtDlpFile), overwrite: true);
            }
            if (NeedsFfmpeg)
            {
                var zip = await GetAsync("ffmpeg", FfmpegPage, FfmpegFile, "checksums.sha256", temp, progress, cancel);
                await Task.Run(() => Unpack(zip, temp), cancel);
            }
        }
        catch (HttpRequestException)
        {
            throw new InvalidOperationException("Couldn't download from GitHub. Check your internet connection and try again.");
        }
        catch (UnauthorizedAccessException)
        {
            throw new InvalidOperationException("ReDownload isn't allowed to write to its own folder. Move it to a folder like Documents.");
        }
        finally
        {
            if (Directory.Exists(temp)) await Cleanup.TryAsync(() => Directory.Delete(temp, recursive: true));
        }
    }

    private bool Has(string file) => File.Exists(Path.Combine(folder, file));

    /// <summary>Downloads one file and compares it with the checksum published next to it.</summary>
    private async Task<string> GetAsync(string tool, string page, string file, string checksums, string temp,
        IProgress<ToolProgress> progress, CancellationToken cancel)
    {
        progress.Report(new ToolProgress(tool, 0));
        var path = Path.Combine(temp, file);

        // Stops when the user cancels, and also when nothing has arrived for a while
        using var patience = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        patience.CancelAfter(Patience);
        try
        {
            var sums = await http.GetStringAsync(page + checksums, patience.Token);

            using var response = await http.GetAsync(page + file, HttpCompletionOption.ResponseHeadersRead, patience.Token);
            response.EnsureSuccessStatusCode();
            var total = response.Content.Headers.ContentLength;

            await using (var from = await response.Content.ReadAsStreamAsync(patience.Token))
            await using (var to = File.Create(path))
            {
                var buffer = new byte[128 * 1024];
                long done = 0;
                var shown = 0;
                while (await from.ReadAsync(buffer, patience.Token) is > 0 and var read)
                {
                    await to.WriteAsync(buffer.AsMemory(0, read), patience.Token);
                    patience.CancelAfter(Patience); // starts counting again

                    done += read;
                    var percent = (int)(done * 100 / (total ?? long.MaxValue));
                    if (percent == shown) continue;
                    shown = percent;
                    progress.Report(new ToolProgress(tool, percent));
                }
            }

            await using var written = File.OpenRead(path);
            var hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(written, cancel));
            // Each line is "checksum  file name"
            if (!sums.Split('\n').Any(line => line.Trim() == $"{hash}  {file}"))
                throw new InvalidOperationException($"The download of {tool} was damaged. Try again.");
            return path;
        }
        catch (Exception e) when (!cancel.IsCancellationRequested && e is OperationCanceledException or HttpIOException or IOException { InnerException: SocketException })
        {
            throw new HttpRequestException("The connection was lost.", e);
        }
    }

    /// <summary>Takes the programs and their licence out of the zip.</summary>
    private void Unpack(string zip, string temp)
    {
        using var archive = ZipFile.OpenRead(zip);
        var files = archive.Entries
            .Where(entry => entry.FullName.Contains("/bin/") && entry.Name is not ("" or "ffplay.exe") || entry.Name == "LICENSE.txt")
            // The .exe files come last. IsNeeded looks for those, so they only exist if everything else does.
            .OrderBy(entry => entry.Name.EndsWith(".exe"))
            .Select(entry => (Entry: entry, Name: entry.Name == "LICENSE.txt" ? "ffmpeg-LICENSE.txt" : entry.Name))
            .ToList();

        foreach (var (entry, name) in files) entry.ExtractToFile(Path.Combine(temp, name), overwrite: true);
        foreach (var (_, name) in files) File.Move(Path.Combine(temp, name), Path.Combine(folder, name), overwrite: true);
    }
}
