using System;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ReDownload;

/// <summary>
/// The side of the app that talks to the Chrome extension. Chrome starts ReDownload.exe a second time without a
/// window, sends it one message through standard input and reads one answer from standard output.
/// Chrome calls this native messaging. BrowserConnection.cs tells Chrome where to find the app.
/// </summary>
internal static class BrowserBridge
{
    // The "key" in extension/manifest.json gives the extension this id on every computer
    public const string ExtensionOrigin = "chrome-extension://njjpdeognfmjmaibjfmbnlcdfcpoobfm/";

    private const int MaxLength = 8192; // the same limit as the pipe in SingleInstance.cs

    private sealed record Request(string? Link, bool Check);
    private sealed record Reply(bool Ok, string? Error = null);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>Chrome passes the extension's address as the first argument.</summary>
    public static bool IsStartedByBrowser(string[] args) =>
        args is [var first, ..] && first.StartsWith("chrome-extension://", StringComparison.Ordinal);

    public static void Run(string origin)
    {
        using var input = Console.OpenStandardInput();
        using var output = Console.OpenStandardOutput();
        try
        {
            var reply = origin == ExtensionOrigin ? Answer(Read(input)) : new Reply(false, "not-allowed");
            Write(output, reply);
        }
        catch (Exception e) when (e is IOException or JsonException)
        {
            // Chrome hung up or sent something broken. It reports the missing answer to the extension.
        }
    }

    private static Reply Answer(Request? request)
    {
        if (request is null) return new Reply(false, "bad-message");
        if (request.Check) return new Reply(true); // only asks whether the connection works
        if (!MainViewModel.IsLink(request.Link)) return new Reply(false, "not-a-link");

        // The link is the only thing that is ever passed on, so a website can't slip in yt-dlp options
        var sent = SingleInstance.IsRunning ? SingleInstance.Send(request.Link) : StartApp(request.Link);
        return sent ? new Reply(true) : new Reply(false, "app-not-reached");
    }

    private static bool StartApp(string link)
    {
        try
        {
            // UseShellExecute: the app must not inherit the input and output that belong to Chrome
            var start = new ProcessStartInfo(Environment.ProcessPath!)
            {
                UseShellExecute = true,
                WorkingDirectory = AppContext.BaseDirectory,
                ArgumentList = { link },
            };
            Process.Start(start)?.Dispose();
            return true;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }

    // A message is its length in 4 bytes, followed by that many bytes of JSON
    private static Request? Read(Stream input)
    {
        Span<byte> size = stackalloc byte[4];
        input.ReadExactly(size);
        var length = BinaryPrimitives.ReadInt32LittleEndian(size);
        if (length is <= 0 or > MaxLength) return null;

        var message = new byte[length];
        input.ReadExactly(message);
        return JsonSerializer.Deserialize<Request>(message, Json);
    }

    private static void Write(Stream output, Reply reply)
    {
        var message = JsonSerializer.SerializeToUtf8Bytes(reply, Json);
        Span<byte> size = stackalloc byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(size, message.Length);
        output.Write(size);
        output.Write(message);
        output.Flush();
    }
}
