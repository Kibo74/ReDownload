using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace ReDownload;

/// <summary>
/// Shows its content by growing to the content's size, like pulling back a cover. The content never
/// gets squeezed, because it's always laid out at full size and only the visible part changes.
/// </summary>
public class Reveal : Decorator
{
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<Reveal, bool>(nameof(IsOpen));
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<Reveal, Orientation>(nameof(Orientation), Orientation.Vertical);

    // How much is visible, from 0 to 1. Motion.axaml animates it; without that it jumps.
    public static readonly StyledProperty<double> AmountProperty =
        AvaloniaProperty.Register<Reveal, double>(nameof(Amount));

    static Reveal()
    {
        AffectsMeasure<Reveal>(AmountProperty, OrientationProperty);
        ClipToBoundsProperty.OverrideDefaultValue<Reveal>(true);
    }

    public bool IsOpen { get => GetValue(IsOpenProperty); set => SetValue(IsOpenProperty, value); }
    public Orientation Orientation { get => GetValue(OrientationProperty); set => SetValue(OrientationProperty, value); }
    public double Amount { get => GetValue(AmountProperty); set => SetValue(AmountProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsOpenProperty) Amount = IsOpen ? 1 : 0;
        // Hidden content can't be reached with Tab
        if (change.Property == IsOpenProperty || change.Property == AmountProperty || change.Property == ChildProperty)
            if (Child is not null) Child.IsVisible = IsOpen || Amount > 0;
        if (change.Property == AmountProperty) Opacity = Math.Clamp(Amount, 0, 1);
    }

    protected override Size MeasureOverride(Size available)
    {
        if (Child is null) return default;
        var vertical = Orientation == Orientation.Vertical;
        Child.Measure(vertical ? available.WithHeight(double.PositiveInfinity) : available.WithWidth(double.PositiveInfinity));
        var full = Child.DesiredSize;
        return vertical ? full.WithHeight(full.Height * Amount) : full.WithWidth(full.Width * Amount);
    }

    protected override Size ArrangeOverride(Size final)
    {
        if (Child is { } child)
            child.Arrange(new Rect(Orientation == Orientation.Vertical
                ? final.WithHeight(child.DesiredSize.Height)
                : final.WithWidth(child.DesiredSize.Width)));
        return final;
    }
}
