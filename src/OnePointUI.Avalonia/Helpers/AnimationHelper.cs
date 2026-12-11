using System.Numerics;
using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Rendering.Composition;

namespace OnePointUI.Avalonia.Helpers;

/// <summary>
///     Composition 动画创建工具：供涟漪、悬停光晕等模板内部件使用。
/// </summary>
public static class AnimationHelper
{
    public const string FinalValue = "this.FinalValue";
    public const string Opacity = "Opacity";
    public const string Offset = "Offset";
    public const string Scale = "Scale";
    public const string Size = "Size";

    /// <summary>
    ///     组合动画的默认时长。
    /// </summary>
    public static TimeSpan DefaultDuration { get; set; } = TimeSpan.FromMilliseconds(450);

    /// <summary>
    ///     组合动画的默认缓动函数。
    /// </summary>
    public static Easing DefaultEasing { get; set; } = new SplineEasing(0.1, 0.9, 0.2);

    public static void OnAttachedToVisualTreeOnce(this Visual control, Action action)
    {
        control.AttachedToVisualTree += AttachedToVisualTree;
        return;

        void AttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
        {
            action();
            control.AttachedToVisualTree -= AttachedToVisualTree;
        }
    }

    public static (CompositionVisual, ScalarKeyFrameAnimation) CreateCompositionFloatAnimation(
        Visual visual,
        float from,
        float to,
        TimeSpan duration,
        Easing? easing = null)
    {
        easing ??= DefaultEasing;

        var elementVisual = ElementComposition.GetElementVisual(visual)!;
        var compositor = elementVisual.Compositor;
        var opacityAnimation = compositor.CreateScalarKeyFrameAnimation();

        opacityAnimation.InsertKeyFrame(0f, from, easing);
        opacityAnimation.InsertKeyFrame(1f, to, easing);
        opacityAnimation.Duration = duration;

        return (elementVisual, opacityAnimation);
    }

    public static (CompositionVisual, Vector3KeyFrameAnimation) CreateCompositionVector3Animation(
        Visual visual,
        Vector3 from,
        Vector3 to,
        TimeSpan duration,
        Easing? easing = null)
    {
        easing ??= DefaultEasing;

        var elementVisual = ElementComposition.GetElementVisual(visual)!;
        var compositor = elementVisual.Compositor;
        var offsetAnimation = compositor.CreateVector3KeyFrameAnimation();

        offsetAnimation.InsertKeyFrame(0f, from, easing);
        offsetAnimation.InsertKeyFrame(1f, to, easing);
        offsetAnimation.Duration = duration;

        return (elementVisual, offsetAnimation);
    }

    public static (CompositionVisual, ScalarKeyFrameAnimation) CreateAutoFinalEasingFloatAnimation(
        Visual visual,
        string property,
        TimeSpan? duration = null,
        Easing? easing = null)
    {
        duration ??= DefaultDuration;
        easing ??= DefaultEasing;

        var elementVisual = ElementComposition.GetElementVisual(visual)!;
        var compositor = elementVisual.Compositor;
        var animation = compositor.CreateScalarKeyFrameAnimation();

        animation.InsertExpressionKeyFrame(1f, FinalValue, easing);
        animation.Duration = duration.Value;
        animation.Target = property;

        return (elementVisual, animation);
    }
}
