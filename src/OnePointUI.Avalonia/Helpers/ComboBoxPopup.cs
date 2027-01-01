using System.Diagnostics;
using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using OnePointUI.Avalonia.Behaviors;

namespace OnePointUI.Avalonia.Helpers;

internal sealed class ComboBoxPopup : Popup
{
    private const double EdgeMargin = 8;
    private static readonly TimeSpan ExpandDuration = TimeSpan.FromMilliseconds(210);

    private bool _isAnimating;
    private bool _hasPlayedOpenAnim;
    private bool _isInitialAligning;
    private bool _isAligning;
    private Control? _animated;
    private TopLevel? _placementRoot;
    private DispatcherTimer? _animTimer;
    private readonly Stopwatch _animStopwatch = new();
    private double _fullHeight;
    private double _selectedCenterY;
    private double _selectedItemHeight;

    public ComboBoxPopup()
    {
        AddHandler(RequestBringIntoViewEvent, (_, e) => e.Handled = true);
        Placement = PlacementMode.BottomEdgeAlignedLeft;
        PlacementConstraintAdjustment = PopupPositionerConstraintAdjustment.SlideX |
                                        PopupPositionerConstraintAdjustment.ResizeX;
        Opened += OnOpened;
        Closed += OnClosed;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsOpenProperty)
        {
            if (IsOpen)
            {
                _hasPlayedOpenAnim = false;
                _fullHeight = 0;
                PopupFadeAnimationHelper.SetIsEnabled(this, false);

                foreach (var viewer in this.GetVisualAncestors().OfType<ScrollViewer>())
                    ScrollViewerSmoothScroll.StopAnimation(viewer);

                UpdateSizeConstraints();
                PrepareHiddenForOpen();
            }
        }
        else if (change.Property == ChildProperty)
        {
            if (change.OldValue is Control oldChild)
                oldChild.SizeChanged -= OnChildSizeChanged;
            if (change.NewValue is Control newChild)
            {
                newChild.SizeChanged += OnChildSizeChanged;
                if (IsOpen && !_hasPlayedOpenAnim)
                    PrepareHiddenForOpen();
            }
        }
    }

    private void PrepareHiddenForOpen()
    {
        if (Child is not { } surface)
            return;

        _animated = surface;
        surface.SetCurrentValue(Visual.OpacityProperty, 0.0);

        var h = surface.Bounds.Height > 0 ? surface.Bounds.Height : Math.Max(32, surface.DesiredSize.Height);
        var w = surface.Bounds.Width > 0 ? surface.Bounds.Width : Math.Max(64, surface.DesiredSize.Width);
        var cy = _selectedCenterY > 0 ? Math.Clamp(_selectedCenterY, 0, h) : h / 2.0;
        surface.Clip = new RectangleGeometry(new Rect(0, Math.Max(0, cy - 8), w, Math.Min(h, 16)));
    }

    private void OnChildSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (!IsOpen || _isAnimating || _isInitialAligning)
            return;

        AlignPopupToSelectedItem();
    }

    private void OnOpened(object? sender, EventArgs e)
    {
        _placementRoot = PlacementTarget is { } target ? TopLevel.GetTopLevel(target) : null;
        if (_placementRoot is not null)
            _placementRoot.SizeChanged += OnPlacementRootSizeChanged;

        PrepareHiddenForOpen();
        LayoutUpdated += OnLayoutUpdated;
        Dispatcher.UIThread.Post(BeginOpenSequence, DispatcherPriority.Render);
    }

    private void OnPlacementRootSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        UpdateSizeConstraints();
        AlignPopupToSelectedItem();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        if (_placementRoot is not null)
            _placementRoot.SizeChanged -= OnPlacementRootSizeChanged;
        _placementRoot = null;

        LayoutUpdated -= OnLayoutUpdated;
        StopClipAnimation();
        _hasPlayedOpenAnim = false;
        _isInitialAligning = false;

        if (_animated is not null)
        {
            _animated.ClearValue(Visual.ClipProperty);
            _animated.ClearValue(Visual.OpacityProperty);
            _animated = null;
        }

        PopupFadeAnimationHelper.SetIsEnabled(this, true);
    }

    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (!_isAnimating && !_isInitialAligning && !_hasPlayedOpenAnim)
            BeginOpenSequence();
    }

    private SelectingItemsControl? FindOwnerSelectingControl()
    {
        if (PlacementTarget is SelectingItemsControl targetSelecting)
            return targetSelecting;

        if (PlacementTarget is TemplatedControl { TemplatedParent: SelectingItemsControl parentSelecting })
            return parentSelecting;

        if (PlacementTarget is Control targetControl)
        {
            return targetControl.FindAncestorOfType<SelectingItemsControl>()
                   ?? targetControl.FindDescendantOfType<SelectingItemsControl>();
        }

        return Child?.FindDescendantOfType<SelectingItemsControl>();
    }

    private (double CenterY, double ItemHeight) GetSelectedItemMetrics(Control surface, double fullHeight)
    {
        var selectingControl = FindOwnerSelectingControl();
        if (selectingControl is null)
            return (fullHeight / 2.0, 32);

        Control? selectedContainer = null;

        if (selectingControl.SelectedItem is not null)
            selectedContainer = selectingControl.ContainerFromItem(selectingControl.SelectedItem) as Control;

        if (selectedContainer is null && selectingControl.SelectedIndex >= 0)
            selectedContainer = selectingControl.ContainerFromIndex(selectingControl.SelectedIndex) as Control;

        if (selectedContainer is not null && selectedContainer.TransformToVisual(surface) is { } itemToSurface)
        {
            var itemRect = new Rect(selectedContainer.Bounds.Size).TransformToAABB(itemToSurface);
            if (itemRect.Height > 0)
            {
                var scrollViewer = selectedContainer.FindAncestorOfType<ScrollViewer>();
                if (scrollViewer is not null)
                {
                    var desiredOffsetY = Math.Max(0, scrollViewer.Offset.Y + itemRect.Center.Y - fullHeight / 2.0);
                    scrollViewer.Offset = new Vector(scrollViewer.Offset.X, desiredOffsetY);

                    if (selectedContainer.TransformToVisual(surface) is { } updatedTransform)
                    {
                        var updatedRect = new Rect(selectedContainer.Bounds.Size).TransformToAABB(updatedTransform);
                        return (Math.Clamp(updatedRect.Center.Y, 0, fullHeight), updatedRect.Height);
                    }
                }

                return (Math.Clamp(itemRect.Center.Y, 0, fullHeight), itemRect.Height);
            }
        }

        if (selectingControl.SelectedIndex >= 0 && selectingControl.ItemCount > 0)
        {
            var estimatedItemHeight = fullHeight / selectingControl.ItemCount;
            return (
                Math.Clamp((selectingControl.SelectedIndex + 0.5) * estimatedItemHeight, 0, fullHeight),
                estimatedItemHeight
            );
        }

        return (fullHeight / 2.0, 32);
    }

    private bool TryGetPlacementBounds(out Rect targetBounds, out Rect viewport, out Vector scale)
    {
        targetBounds = default;
        viewport = default;
        scale = default;
        if (PlacementTarget is not { } target ||
            TopLevel.GetTopLevel(target) is not { } root ||
            target.TransformToVisual(root) is not { } transform)
            return false;

        targetBounds = new Rect(target.Bounds.Size).TransformToAABB(transform);
        viewport = new Rect(root.ClientSize)
            .Deflate(root.InsetsManager?.SafeAreaPadding ?? default)
            .Deflate(new Thickness(EdgeMargin));
        scale = InheritsTransform
            ? new Vector(
                Math.Sqrt(transform.M11 * transform.M11 + transform.M12 * transform.M12),
                Math.Sqrt(transform.M21 * transform.M21 + transform.M22 * transform.M22))
            : new Vector(1, 1);
        return double.IsFinite(scale.X) && scale.X > 0 &&
               double.IsFinite(scale.Y) && scale.Y > 0 &&
               double.IsFinite(viewport.Width) && double.IsFinite(viewport.Height);
    }

    private void UpdateSizeConstraints()
    {
        if (Child is not { } surface ||
            !TryGetPlacementBounds(out var targetBounds, out var viewport, out var scale))
            return;

        // Bound the initial host layout as well as the surface, including its shadow margins.
        var maxWidth = Math.Max(0, Math.Floor(viewport.Width / scale.X));
        if (Math.Abs(MaxWidth - maxWidth) > 0.5)
            SetCurrentValue(MaxWidthProperty, maxWidth);

        var surfaceMaxWidth = Math.Max(0, maxWidth - surface.Margin.Left - surface.Margin.Right);
        var minWidth = Math.Min(targetBounds.Width / scale.X, surfaceMaxWidth);
        if (Math.Abs(surface.MinWidth - minWidth) > 0.5)
            surface.SetCurrentValue(MinWidthProperty, minWidth);
        if (Math.Abs(surface.MaxWidth - surfaceMaxWidth) > 0.5)
            surface.SetCurrentValue(MaxWidthProperty, surfaceMaxWidth);

        var maxHeight = Math.Max(0, Math.Min(MaxHeight, Math.Floor(viewport.Height / scale.Y))
                                    - surface.Margin.Top - surface.Margin.Bottom);
        if (Math.Abs(surface.MaxHeight - maxHeight) > 0.5)
            surface.SetCurrentValue(MaxHeightProperty, maxHeight);
    }

    private void AlignPopupToSelectedItem()
    {
        if (_isAligning || Child is not { } surface ||
            !TryGetPlacementBounds(out var targetBounds, out var viewport, out var scale))
            return;

        _isAligning = true;
        try
        {
            UpdateSizeConstraints();

            // The popup host owns measurement. Remeasuring here with a different constraint
            // invalidates its layout on every pass when an item is wider than the viewport.
            var fullHeight = surface.Bounds.Height > 0
                ? Math.Min(surface.Bounds.Height, surface.MaxHeight)
                : Math.Min(surface.DesiredSize.Height, surface.MaxHeight);
            if (!double.IsFinite(fullHeight) || fullHeight <= 0)
                return;

            _fullHeight = fullHeight;
            (_selectedCenterY, _selectedItemHeight) = GetSelectedItemMetrics(surface, fullHeight);

            var desiredTop = targetBounds.Center.Y - _selectedCenterY * scale.Y;
            var clampedTop = Math.Clamp(
                desiredTop,
                viewport.Top,
                Math.Max(viewport.Top, viewport.Bottom - fullHeight * scale.Y));

            var offset = (clampedTop - targetBounds.Bottom) / scale.Y;
            if (Placement != PlacementMode.BottomEdgeAlignedLeft)
                Placement = PlacementMode.BottomEdgeAlignedLeft;

            if (Math.Abs(VerticalOffset - offset) > 0.5)
                VerticalOffset = offset;
        }
        finally
        {
            _isAligning = false;
        }
    }

    private void BeginOpenSequence()
    {
        if (_hasPlayedOpenAnim || !IsOpen || Child is not { } surface)
            return;

        _isInitialAligning = true;
        AlignPopupToSelectedItem();

        if (_fullHeight <= 0 || surface.Bounds.Height <= 0)
        {
            // Wait for the next layout instead of spinning when no height is available.
            _isInitialAligning = false;
            return;
        }

        _isInitialAligning = false;
        _hasPlayedOpenAnim = true;
        StopClipAnimation();

        _animated = surface;
        _isAnimating = true;

        ApplyClipAtProgress(0, _animated);
        _animated.SetCurrentValue(Visual.OpacityProperty, 0.0);

        _animStopwatch.Restart();
        _animTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, OnClipAnimTick);
        _animTimer.Start();
    }

    private void OnClipAnimTick(object? sender, EventArgs e)
    {
        if (_animated is null || !IsOpen)
        {
            StopClipAnimation();
            return;
        }

        var rawT = Math.Clamp(_animStopwatch.Elapsed.TotalMilliseconds / ExpandDuration.TotalMilliseconds, 0.0, 1.0);
        var easedT = new CubicEaseOut().Ease(rawT);

        ApplyClipAtProgress(easedT, _animated);

        if (rawT >= 1.0)
        {
            StopClipAnimation();
            _animated.SetCurrentValue(Visual.OpacityProperty, 1.0);
            _animated.ClearValue(Visual.ClipProperty);
        }
    }

    private void ApplyClipAtProgress(double progress, Control surface)
    {
        var width = surface.Bounds.Width > 0 ? surface.Bounds.Width : surface.DesiredSize.Width;
        var height = surface.Bounds.Height > 0 ? surface.Bounds.Height : _fullHeight;
        if (width <= 0 || height <= 0)
            return;

        var centerY = Math.Clamp(_selectedCenterY, 0, height);
        var initialHalfSpan = Math.Max(8.0, (_selectedItemHeight > 0 ? _selectedItemHeight : 32.0) / 2.0);
        var maxHalfSpan = Math.Max(centerY, height - centerY);
        var currentHalfSpan = initialHalfSpan + (maxHalfSpan - initialHalfSpan) * progress;

        var clipTop = Math.Clamp(centerY - currentHalfSpan, 0, height);
        var clipBottom = Math.Clamp(centerY + currentHalfSpan, 0, height);

        if (clipBottom <= clipTop)
            clipBottom = Math.Min(height, clipTop + 1);

        surface.Clip = new RectangleGeometry(new Rect(0, clipTop, width, clipBottom - clipTop));
        surface.SetCurrentValue(Visual.OpacityProperty, Math.Clamp(progress / 0.4, 0.0, 1.0));
    }

    private void StopClipAnimation()
    {
        _animStopwatch.Stop();
        _animTimer?.Stop();
        _animTimer = null;
        _isAnimating = false;
    }
}