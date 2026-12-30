using System.Diagnostics;
using System.Text;

namespace ReDownload.Core;

public sealed class YtDlp(string exePath)
{
    public async Task<int> RunAsync(
        IEnumerable<string> args, Action<string> onLine, CancellationToken cancel)
    {
        if (!File.Exists(exePath))
            throw new FileNotFoundException($"{Path.GetFileName(exePath)} is missing. Put it in {Path.GetDirectoryName(exePath)}");

        // yt-dlp.exe unpacks itself into the temp folder and can't clean up if it's stopped early,
        // so each run gets its own temp folder that we delete afterwards
        var temp = Directory.CreateTempSubdirectory("redownload-").FullName;
        try
        {
            var info = new ProcessStartInfo(exePath)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
                Environment = { ["TMP"] = temp, ["TEMP"] = temp },
            };
            foreach (var arg in args) info.ArgumentList.Add(arg);

            using var process = Process.Start(info)
                ?? throw new InvalidOperationException("yt-dlp didn't start.");

            // Cancelling stops yt-dlp and any ffmpeg it started
            using var registration = cancel.Register(() => process.Kill(entireProcessTree: true));

            var gate = new Lock();
            await Task.WhenAll(
                ReadLinesAsync(process.StandardOutput),
                ReadLinesAsync(process.StandardError));
            await process.WaitForExitAsync();

            cancel.ThrowIfCancellationRequested();
            return process.ExitCode;

            async Task ReadLinesAsync(StreamReader reader)
            {
                while (await reader.ReadLineAsync().ConfigureAwait(false) is { } line)
                    lock (gate) onLine(line); // never two lines at once
            }
        }
        finally
        {
            await Cleanup.TryAsync(() => Directory.Delete(temp, recursive: true));
        }
    }
}
