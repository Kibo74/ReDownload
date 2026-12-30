using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace ReDownload;

/// <summary>
/// Fades the top and bottom of a scrolling list, but only where there is more to scroll to.
/// It's an attached property: a setting that this class adds to a control it doesn't own.
/// </summary>
public static class EdgeFade
{
    public static readonly AttachedProperty<double> SizeProperty =
        AvaloniaProperty.RegisterAttached<ScrollViewer, double>("Size", typeof(EdgeFade));

    public static double GetSize(ScrollViewer viewer) => viewer.GetValue(SizeProperty);
    public static void SetSize(ScrollViewer viewer, double value) => viewer.SetValue(SizeProperty, value);

    static EdgeFade() => SizeProperty.Changed.AddClassHandler<ScrollViewer>((viewer, _) =>
    {
        viewer.ScrollChanged -= OnScrollChanged;
        viewer.ScrollChanged += OnScrollChanged;
    });

    private static void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        var viewer = (ScrollViewer)sender!;
        var height = viewer.Viewport.Height;
        if (height <= 0) return;

        var above = viewer.Offset.Y;
        var below = viewer.Extent.Height - height - above;
        var size = GetSize(viewer);

        // A mask hides whatever is under its transparent parts
        viewer.OpacityMask = new LinearGradientBrush
        {
            StartPoint = RelativePoint.TopLeft,
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Colors.Transparent, 0),
                new GradientStop(Colors.Black, Math.Clamp(above, 0, size) / height),
                new GradientStop(Colors.Black, 1 - Math.Clamp(below, 0, size) / height),
                new GradientStop(Colors.Transparent, 1),
            },
        };
    }
}
