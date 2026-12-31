namespace ReDownload.Core;

/// <summary>Explains yt-dlp's most common errors in plain words.</summary>
public static class ErrorText
{
    public static string Explain(string error)
    {
        bool Has(string text) => error.Contains(text, StringComparison.OrdinalIgnoreCase);

        // First, because these can contain "HTTP Error 403" too
        if (Has("Unable to obtain version info") || Has("Unable to fetch"))
            return "Couldn't get the update from GitHub. Check your internet connection or try again later.";
        if (Has("Insufficient permissions to write"))
            return "yt-dlp isn't allowed to change its own file. Move ReDownload to a folder like Documents.";
        if (Has("You do not have access to this post"))
            return "Patreon says you can't view this post. Your login may have expired, so export a new cookies.txt.";
        if (Has("Netscape format") || Has("Netscape formatted"))
            return "cookies.txt isn't in the right format. Export it again in \"Netscape\" format.";
        if (Has("HTTP Error 401") || Has("HTTP Error 403"))
            return "The site refused the request. Your login may have expired, so try a new cookies.txt.";
        if (Has("HTTP Error 404"))
            return "Nothing was found at that link.";
        if (Has("Unsupported URL") || Has("No supported media found"))
            return "There's no video at that link that yt-dlp can download.";
        if (Has("no such option") || Has("ambiguous option"))
            return $"yt-dlp doesn't know one of your extra options: {error}";
        return error;
    }
}
