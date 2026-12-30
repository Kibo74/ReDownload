namespace ReDownload.Core;

public static class CommandBuilder
{
    public static List<string> Build(DownloadOptions options)
    {
        List<string> args =
        [
            // Same settings as the bat file
            "-P", options.OutputFolder,
            "--concurrent-fragments", "1",
            "--fragment-retries", "infinite",
            "--retries", "infinite",
            "--force-ipv4",

            .. OutputParser.Arguments,
        ];

        if (options.CookiesFile is not null)
            args.AddRange(["--cookies", options.CookiesFile]);

        args.AddRange(options.Quality switch
        {
            Quality.P1080 => ["-S", "res:1080"],
            Quality.Custom => BuildCustom(options.Custom),
            Quality.AudioOnly => ["--extract-audio", "--audio-format", "mp3"],
            _ => Array.Empty<string>(),
        });

        if (options.IsClip)
        {
            var start = options.Start ?? TimeSpan.Zero;
            var end = options.End is { } e ? ClipTime.ToSeconds(e) : "inf";
            args.AddRange(["--download-sections", $"*{ClipTime.ToSeconds(start)}-{end}"]);
            if (options.ExactCut) args.Add("--force-keyframes-at-cuts");

            // The times go in the file name, so a clip can't clash with the full video or another clip
            var endName = options.End is { } e2 ? ClipTime.ToFileName(e2) : "end";
            args.AddRange(["-o", $"%(title)s [%(id)s] [{ClipTime.ToFileName(start)}-{endName}].%(ext)s"]);
        }

        // Last, so that they win over the options above
        if (options.Quality == Quality.Custom && ExtraOptions.TrySplit(options.Custom.Extra, out var extra))
            args.AddRange(extra);

        // Everything after "--" is a link, never an option
        args.AddRange(["--", options.Url]);
        return args;
    }

    private static string[] BuildCustom(CustomQuality custom)
    {
        List<string> args = [];

        // -S sorts the available formats and takes the first, so if there's no exact match you
        // still get the closest one. The codec goes first: H.264 in 1080p beats AV1 in 4K.
        List<string> sort = [];
        if (custom.Codec is not null) sort.Add($"vcodec:{custom.Codec}");
        if (custom.Resolution is not null) sort.Add($"res:{custom.Resolution}");
        if (sort.Count > 0) args.AddRange(["-S", string.Join(',', sort)]);

        // Remuxing moves the same video into another kind of file, without losing quality
        if (custom.FileType is { } type)
            args.AddRange(["--merge-output-format", type, "--remux-video", type]);

        return [.. args];
    }
}
