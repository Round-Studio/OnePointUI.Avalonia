using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;

namespace OnePointUI.Avalonia.Styling.Controls.OnePointControls.Effects;

/// <summary>
///     Material 风格的交互涟漪：包裹任意内容，按下时从指针位置扩散涟漪。
/// </summary>
public sealed partial class RippleEffect : ContentControl
{
    public static readonly StyledProperty<IBrush> RippleFillProperty =
        AvaloniaProperty.Register<RippleEffect, IBrush>(nameof(RippleFill), Brushes.White);

    public static readonly StyledProperty<double> RippleOpacityProperty =
        AvaloniaProperty.Register<RippleEffect, double>(nameof(RippleOpacity), 0.6d);

    public static readonly StyledProperty<bool> RaiseRippleCenterProperty =
        AvaloniaProperty.Register<RippleEffect, bool>(nameof(RaiseRippleCenter));

    private Ripple? _last;
    private byte _pointers;

    private Canvas PART_RippleCanvasRoot = null!;

    public IBrush RippleFill
    {
        get => GetValue(RippleFillProperty);
        set => SetValue(RippleFillProperty, value);
    }

    public double RippleOpacity
    {
        get => GetValue(RippleOpacityProperty);
        set => SetValue(RippleOpacityProperty, value);
    }

    public bool RaiseRippleCenter
    {
        get => GetValue(RaiseRippleCenterProperty);
        set => SetValue(RaiseRippleCenterProperty, value);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        PointerReleased += PointerReleasedHandler;
        PointerPressed += PointerPressedHandler;
        PointerCaptureLost += PointerCaptureLostHandler;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        PointerReleased -= PointerReleasedHandler;
        PointerPressed -= PointerPressedHandler;
        PointerCaptureLost -= PointerCaptureLostHandler;
    }

    private void PointerPressedHandler(object? sender, PointerPressedEventArgs e)
    {
        if (_pointers != 0) return;
        // Only first pointer can arrive a ripple
        _pointers++;
        var r = CreateRipple(e, RaiseRippleCenter);
        _last = r;

        // Attach ripple instance to canvas
        PART_RippleCanvasRoot.Children.Add(r);
        r.RunFirstStep();
    }

    private void PointerReleasedHandler(object? sender, PointerReleasedEventArgs e)
    {
        RemoveLastRipple();
    }

    private void PointerCaptureLostHandler(object? sender, PointerCaptureLostEventArgs e)
    {
        RemoveLastRipple();
    }

    private void RemoveLastRipple()
    {
        if (_last == null)
            return;

        _pointers--;

        // This way to handle pointer released is pretty tricky
        // could have better way to improve
        OnReleaseHandler(_last);
        _last = null;
    }

    private void OnReleaseHandler(Ripple r)
    {
        // Fade out ripple
        r.RunSecondStep();

        // Remove ripple from canvas to finalize ripple instance
        DispatcherTimer.RunOnce(RemoveRippleTask, Ripple.Duration);
        return;

        void RemoveRippleTask()
        {
            PART_RippleCanvasRoot.Children.Remove(r);
        }
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        // Find canvas host
        PART_RippleCanvasRoot = e.NameScope.Find<Canvas>(nameof(PART_RippleCanvasRoot))!;
    }

    private Ripple CreateRipple(PointerPressedEventArgs e, bool center)
    {
        var w = Bounds.Width;
        var h = Bounds.Height;

        var r = new Ripple(w, h)
        {
            Fill = RippleFill
        };

        if (center) r.Margin = new Thickness(w / 2, h / 2, 0, 0);
        else r.SetupInitialValues(e, this);

        return r;
    }
}
