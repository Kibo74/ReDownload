using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;

namespace ReDownload;

/// <summary>A TextBlock that splits a long title into lines of about the same length.</summary>
public class BalancedTextBlock : TextBlock
{
    protected override Type StyleKeyOverride => typeof(TextBlock); // use the normal TextBlock styles

    protected override Size MeasureOverride(Size available)
    {
        var size = base.MeasureOverride(available);
        var lines = TextLayout.TextLines.Count;
        if (lines < 2 || double.IsInfinity(available.Width) || IsCutOff()) return size;

        // Look for the narrowest width that still needs the same number of lines
        double tooNarrow = available.Width / lines / 2, fits = available.Width;
        while (fits - tooNarrow > 2)
        {
            var width = (tooNarrow + fits) / 2;
            base.MeasureOverride(available.WithWidth(width));
            if (TextLayout.TextLines.Count > lines || IsCutOff()) tooNarrow = width;
            else fits = width;
        }
        return base.MeasureOverride(available.WithWidth(fits)).WithWidth(fits);
    }

    private bool IsCutOff() => TextLayout.TextLines.Any(line => line.HasCollapsed);
}
