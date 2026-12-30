using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Media.Transformation;
using Avalonia.Threading;

namespace ReDownload;

/// <summary>A one-row ListBox with a pill that glides to the selected item.</summary>
[PseudoClasses(":ready")]
public class SegmentedList : ListBox
{
    private Border? _pill;

    // The template itself is in Styles.axaml. This picks out the parts we have to move.
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _pill = e.NameScope.Find<Border>("PART_Pill");
        if (e.NameScope.Find<Panel>("PART_Track") is { } track) track.SizeChanged += (_, _) => MovePill();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedIndexProperty) MovePill();
    }

    private void MovePill()
    {
        if (_pill is null || ContainerFromIndex(SelectedIndex) is not { Bounds.Width: > 0 } item) return;
        _pill.Width = item.Bounds.Width;

        var transform = TransformOperations.CreateBuilder(1);
        transform.AppendTranslate(item.Bounds.X, 0);
        _pill.RenderTransform = transform.Build();

        // Only glide after the first placement, or the pill would slide in when the app starts
        Dispatcher.UIThread.Post(() => PseudoClasses.Set(":ready", true), DispatcherPriority.Background);
    }
}
