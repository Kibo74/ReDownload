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

    // How many pixels the dragged handle is drawn past its limit
    public static readonly StyledProperty<double> PullProperty =
        AvaloniaProperty.Register<ClipTimeline, double>(nameof(Pull));

    private const double HandleWidth = 10;
    private const double MaxPull = 18;
    private enum Handle { None, Start, End }
    private Handle _dragging;
    private Handle _lastDragged;
    private double _grabbedAt;

    static ClipTimeline() =>
        AffectsRender<ClipTimeline>(DurationProperty, StartProperty, EndProperty, TrackBrushProperty, AccentBrushProperty, PullProperty);

    public double Duration { get => GetValue(DurationProperty); set => SetValue(DurationProperty, value); }
    public double Start { get => GetValue(StartProperty); set => SetValue(StartProperty, value); }
    public double End { get => GetValue(EndProperty); set => SetValue(EndProperty, value); }
    public double Pull { get => GetValue(PullProperty); set => SetValue(PullProperty, value); }
    public IBrush? TrackBrush { get => GetValue(TrackBrushProperty); set => SetValue(TrackBrushProperty, value); }
    public IBrush? AccentBrush { get => GetValue(AccentBrushProperty); set => SetValue(AccentBrushProperty, value); }

    public override void Render(DrawingContext context)
    {
        if (Duration <= 0) return;
        var left = ToX(Start) + (_lastDragged == Handle.Start ? Pull : 0);
        var right = ToX(End) + (_lastDragged == Handle.End ? Pull : 0);

        // The bar stretches along when a handle is pulled past its end
        var bar = new Rect(new Point(Math.Min(0, left - HandleWidth), 0),
            new Point(Math.Max(Bounds.Width, right + HandleWidth), Bounds.Height));
        context.DrawRectangle(TrackBrush, null, bar, 4, 4);

        // The handles sit on the outside of the clip, so they can touch but never overlap
        var clip = new Rect(new Point(left - HandleWidth, 0), new Point(right + HandleWidth, Bounds.Height));
        using (context.PushOpacity(0.2)) context.DrawRectangle(AccentBrush, null, clip, 4, 4);
        context.DrawRectangle(AccentBrush, null, clip.WithWidth(HandleWidth), 4, 4);
        context.DrawRectangle(AccentBrush, null, new Rect(clip.Right - HandleWidth, 0, HandleWidth, clip.Height), 4, 4);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var x = e.GetPosition(this).X;
        // Pressing anywhere grabs the nearest handle
        var (toStart, toEnd) = (x - ToX(Start), x - ToX(End));
        _dragging = Math.Abs(toStart + HandleWidth / 2) <= Math.Abs(toEnd - HandleWidth / 2) ? Handle.Start : Handle.End;
        // Remember where on the handle you pressed, so it doesn't jump to the mouse
        var offset = _dragging == Handle.Start ? toStart : toEnd;
        _grabbedAt = Math.Abs(offset) <= HandleWidth ? offset : 0;
        _lastDragged = _dragging;
        PseudoClasses.Set(":dragging", true);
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
        StopDragging();
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        StopDragging();
    }

    private void StopDragging()
    {
        _dragging = Handle.None;
        PseudoClasses.Set(":dragging", false); // turns the spring-back animation on again
        Pull = 0;
    }

    private void MoveHandle(double x)
    {
        if (Duration <= 1 || Bounds.Width <= 0) return;
        x -= _grabbedAt;
        var seconds = Math.Round((x - HandleWidth) / (Bounds.Width - 2 * HandleWidth) * Duration);

        // SetCurrentValue changes the value without breaking the binding
        if (_dragging == Handle.Start) SetCurrentValue(StartProperty, Math.Clamp(seconds, 0, Math.Max(0, End - 1)));
        else SetCurrentValue(EndProperty, Math.Clamp(seconds, Math.Min(Start + 1, Duration), Duration));

        // Past the ends of the video the handle follows less and less, like a rubber band.
        // Against the other handle it just stops.
        var past = _dragging == Handle.Start ? Math.Min(0, x - ToX(0)) : Math.Max(0, x - ToX(Duration));
        Pull = MaxPull * past / (Math.Abs(past) + 60);
    }

    private double ToX(double seconds) => HandleWidth + Math.Clamp(seconds / Duration, 0, 1) * (Bounds.Width - 2 * HandleWidth);
}
