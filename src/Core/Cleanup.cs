namespace ReDownload.Core;

internal static class Cleanup
{
    /// <summary>Tries a delete a few times, because Windows can keep a stopped program's files locked for a moment.</summary>
    public static async Task TryAsync(Action delete)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            try { delete(); return; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { await Task.Delay(200); }
        }
    }
}
