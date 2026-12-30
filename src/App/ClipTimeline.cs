using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;

namespace ReDownload;

/// <summary>A bar for the whole video with two handles that mark the clip. All values are in seconds.</summary>
public class ClipTimeline : Control
{
    // StyledProperty is Avalonia's own kind of property. It's what makes {Binding} work on a control.
    public static readonly StyledProperty<double> DurationProperty =
        AvaloniaProperty.Register<ClipTimeline, double>(nameof(Duration));
    public static readonly StyledProperty<double> StartProperty =
        AvaloniaProperty.Register<ClipTimeline, double>(nameof(Start), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<double> EndProperty =
        AvaloniaProperty.Register<ClipTimeline, double>(nameof(End), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<IBrush?> TrackBrushProperty =
        AvaloniaProperty.Register<ClipTimeline, IBrush?>(nameof(TrackBrush));
    public static readonly StyledProperty<IBrush?> AccentBrushProperty =
        AvaloniaProperty.Register<ClipTimeline, IBrush?>(nameof(AccentBrush));

    private const double HandleWidth = 10;
    private enum Handle { None, Start, End }
    private Handle _dragging;

    static ClipTimeline() =>
        AffectsRender<ClipTimeline>(DurationProperty, StartProperty, EndProperty, TrackBrushProperty, AccentBrushProperty);

    public double Duration { get => GetValue(DurationProperty); set => SetValue(DurationProperty, value); }
    public double Start { get => GetValue(StartProperty); set => SetValue(StartProperty, value); }
    public double End { get => GetValue(EndProperty); set => SetValue(EndProperty, value); }
    public IBrush? TrackBrush { get => GetValue(TrackBrushProperty); set => SetValue(TrackBrushProperty, value); }
    public IBrush? AccentBrush { get => GetValue(AccentBrushProperty); set => SetValue(AccentBrushProperty, value); }

    public override void Render(DrawingContext context)
    {
        context.DrawRectangle(TrackBrush, null, new Rect(Bounds.Size), 8, 8);
        if (Duration <= 0) return;

        var clip = new Rect(new Point(ToX(Start), 0), new Point(ToX(End), Bounds.Height));
        using (context.PushOpacity(0.2)) context.DrawRectangle(AccentBrush, null, clip, 6, 6);
        context.DrawRectangle(AccentBrush, null, clip.WithWidth(HandleWidth), 4, 4);
        context.DrawRectangle(AccentBrush, null, new Rect(clip.Right - HandleWidth, 0, HandleWidth, clip.Height), 4, 4);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var x = e.GetPosition(this).X;
        // Pressing anywhere grabs the nearest handle
        _dragging = Math.Abs(x - ToX(Start)) <= Math.Abs(x - ToX(End)) ? Handle.Start : Handle.End;
        e.Pointer.Capture(this); // keep getting moves when the mouse leaves the bar
        MoveHandle(x);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_dragging != Handle.None) MoveHandle(e.GetPosition(this).X);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _dragging = Handle.None;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _dragging = Handle.None;
    }

    private void MoveHandle(double x)
    {
        if (Duration <= 1 || Bounds.Width <= 0) return;
        var seconds = Math.Round(x / Bounds.Width * Duration);

        // SetCurrentValue changes the value without breaking the binding
        if (_dragging == Handle.Start) SetCurrentValue(StartProperty, Math.Clamp(seconds, 0, Math.Max(0, End - 1)));
        else SetCurrentValue(EndProperty, Math.Clamp(seconds, Math.Min(Start + 1, Duration), Duration));
    }

    private double ToX(double seconds) => Math.Clamp(seconds / Duration, 0, 1) * Bounds.Width;
}
