using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;

namespace ReDownload;

internal static class ThumbnailLoader
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(20),
        MaxResponseContentBufferSize = 20_000_000,
    };

    /// <returns>Null if there's no thumbnail or it can't be loaded. The app works fine without one.</returns>
    public static async Task<Bitmap?> LoadAsync(string? url, CancellationToken cancel)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")) return null;
        try
        {
            var bytes = await Http.GetByteArrayAsync(uri, cancel);
            // Decoding takes a moment, so it stays off the UI thread
            return await Task.Run(() => Bitmap.DecodeToWidth(new MemoryStream(bytes), 1200), cancel);
        }
        catch (Exception) when (!cancel.IsCancellationRequested)
        {
            return null;
        }
    }
}
