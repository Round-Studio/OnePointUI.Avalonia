using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.VisualTree;
using OnePointUI.Avalonia.Behaviors;

namespace OnePointUI.Avalonia.Helpers;

internal sealed class ComboBoxPopup : Popup
{
    private const double Gap = 4;

    public ComboBoxPopup()
    {
        // 先让下拉列表滚到选中项，剩余的请求不能再冒泡到页面。
        AddHandler(RequestBringIntoViewEvent, (_, e) => e.Handled = true);
        PlacementConstraintAdjustment = PopupPositionerConstraintAdjustment.SlideX |
                                        PopupPositionerConstraintAdjustment.ResizeX;
        Opened += OnOpened;
        Closed += (_, _) => LayoutUpdated -= OnLayoutUpdated;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != IsOpenProperty || !IsOpen)
            return;

        // 打开前的滚轮动画可能还在改变锚点的位置。
        foreach (var viewer in this.GetVisualAncestors().OfType<ScrollViewer>())
            ScrollViewerSmoothScroll.StopAnimation(viewer);

        // 首次测量时就限制视口，确保 ComboBox 滚动到选中项时使用最终高度。
        UpdatePlacement();
    }

    private void OnOpened(object? sender, EventArgs e)
    {
        UpdatePlacement();
        LayoutUpdated += OnLayoutUpdated;
    }

    private void OnLayoutUpdated(object? sender, EventArgs e) => UpdatePlacement();

    private void UpdatePlacement()
    {
        if (PlacementTarget is not { } target || Child is not { } surface ||
            TopLevel.GetTopLevel(target) is not { } root ||
            target.TransformToVisual(root) is not { } transform)
            return;

        var bounds = new Rect(target.Bounds.Size).TransformToAABB(transform);
        var viewport = new Rect(root.ClientSize).Deflate(root.InsetsManager?.SafeAreaPadding ?? default);
        var above = bounds.Top - viewport.Top - Gap;
        var below = viewport.Bottom - bounds.Bottom - Gap;
        var scale = InheritsTransform ? Math.Sqrt(transform.M21 * transform.M21 + transform.M22 * transform.M22) : 1;
        if (scale <= 0)
            return;

        // 阴影用的 Margin 不占下拉面的可见高度。两侧都放不下时在较大的一侧内部滚动。
        var maxHeight = Math.Max(0, Math.Floor(Math.Max(above, below) / scale));
        if (surface.MaxHeight != maxHeight)
            surface.MaxHeight = maxHeight;

        var openAbove = surface.Bounds.Height * scale > below && above > below;
        var placement = openAbove ? PlacementMode.TopEdgeAlignedLeft : PlacementMode.BottomEdgeAlignedLeft;
        if (Placement != placement)
        {
            Placement = placement;
            VerticalOffset = openAbove ? -Gap : Gap;
        }
    }
}
