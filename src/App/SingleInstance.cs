using System;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ReDownload;

/// <summary>
/// Keeps ReDownload to one window. A second start hands its link to the first one and quits.
/// The mutex says whether the app is already running, and the pipe carries the link between them.
/// </summary>
internal sealed class SingleInstance : IDisposable
{
    private const string MutexName = @"Local\ReDownload";
    private const int MaxLength = 8192;
    private static readonly string PipeName = $"ReDownload-{Environment.UserName}";

    private readonly Mutex _mutex;
    private readonly CancellationTokenSource _stop = new();

    public SingleInstance()
    {
        _mutex = new Mutex(initiallyOwned: true, MutexName, out var isFirst);
        IsFirst = isFirst;
    }

    public bool IsFirst { get; }

    /// <summary>Whether a window is open, without becoming the first instance yourself.</summary>
    public static bool IsRunning
    {
        get
        {
            if (!Mutex.TryOpenExisting(MutexName, out var mutex)) return false;
            mutex.Dispose();
            return true;
        }
    }

    /// <summary>Sends a link to the window that's already open. An empty one only brings it to the front.</summary>
    /// <returns>False if the window didn't take it.</returns>
    public static bool Send(string link)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", PipeName, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            pipe.Connect(5000); // it may still be starting
            // Windows lets only the program you just started take the front, so pass that right on
            if (OperatingSystem.IsWindows()) AllowSetForegroundWindow(AnyProcess);
            pipe.Write(Encoding.UTF8.GetBytes(link));
            return true;
        }
        catch (Exception e) when (e is IOException or TimeoutException or UnauthorizedAccessException)
        {
            return false; // the other window is just closing
        }
    }

    /// <summary>Waits for links until the app closes. The callback doesn't run on the UI thread.</summary>
    public async Task ListenAsync(Action<string> onLink)
    {
        var buffer = new byte[MaxLength];
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                // CurrentUserOnly: other accounts on this computer can't connect
                await using var pipe = new NamedPipeServerStream(PipeName, PipeDirection.In, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(_stop.Token).ConfigureAwait(false);

                using var limit = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
                limit.CancelAfter(2000); // or a program that connects and says nothing would block us
                var length = await pipe.ReadAtLeastAsync(buffer, MaxLength, throwOnEndOfStream: false, limit.Token)
                    .ConfigureAwait(false);
                onLink(Encoding.UTF8.GetString(buffer, 0, length));
            }
            catch (Exception e) when (e is IOException or OperationCanceledException or UnauthorizedAccessException)
            {
                try { await Task.Delay(200, _stop.Token).ConfigureAwait(false); }
                catch (OperationCanceledException) { }
            }
        }
    }

    public void Dispose()
    {
        _stop.Cancel();
        _mutex.Dispose();
    }

    private const int AnyProcess = -1;

    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(int processId);
}
