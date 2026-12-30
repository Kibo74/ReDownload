using System.Text;

namespace ReDownload.Core;

public static class ExtraOptions
{
    /// <summary>
    /// Splits text into separate arguments at the spaces, except inside quotes. A terminal normally
    /// does this, but we start yt-dlp without one.
    /// </summary>
    /// <returns>False if a quote is never closed.</returns>
    public static bool TrySplit(string? text, out List<string> args)
    {
        args = [];
        StringBuilder? current = null; // null between two arguments
        char? quote = null;

        foreach (var c in text ?? "")
        {
            if (c == quote) quote = null;
            else if (quote is null && (c is '"' or '\'')) { quote = c; current ??= new(); }
            else if (quote is null && char.IsWhiteSpace(c))
            {
                if (current is not null) args.Add(current.ToString());
                current = null;
            }
            else (current ??= new()).Append(c);
        }

        if (current is not null) args.Add(current.ToString());
        return quote is null;
    }
}
