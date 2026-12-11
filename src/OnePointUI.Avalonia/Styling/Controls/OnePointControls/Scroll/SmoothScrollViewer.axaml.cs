using Avalonia;
using Avalonia.Controls;

namespace OnePointUI.Avalonia.Styling.Controls.OnePointControls.Scroll;

/// <summary>
///     带平滑滚动动画的 <see cref="ScrollViewer" />：滚轮每格滚动 <see cref="SmoothScrollingStep" />，
///     偏移量通过 <see cref="AnimatableOffset"/> 过渡到目标位置。
/// </summary>
public sealed partial class SmoothScrollViewer : ScrollViewer
{
    public static readonly StyledProperty<bool> UseSmoothScrollingProperty =
        AvaloniaProperty.Register<SmoothScrollViewer, bool>(nameof(UseSmoothScrolling), true);

    public static readonly StyledProperty<double> SmoothScrollingStepProperty =
        AvaloniaProperty.Register<SmoothScrollViewer, double>(nameof(SmoothScrollingStep), 200d);

    public static readonly StyledProperty<bool> UseCustomScrollAnimationProperty =
        AvaloniaProperty.Register<SmoothScrollViewer, bool>(nameof(UseCustomScrollAnimation));

    protected override Type StyleKeyOverride { get; } = typeof(SmoothScrollViewer);

    public bool UseSmoothScrolling
    {
        get => GetValue(UseSmoothScrollingProperty);
        set => SetValue(UseSmoothScrollingProperty, value);
    }

    public double SmoothScrollingStep
    {
        get => GetValue(SmoothScrollingStepProperty);
        set => SetValue(SmoothScrollingStepProperty, value);
    }

    public bool UseCustomScrollAnimation
    {
        get => GetValue(UseCustomScrollAnimationProperty);
        set => SetValue(UseCustomScrollAnimationProperty, value);
    }
}
