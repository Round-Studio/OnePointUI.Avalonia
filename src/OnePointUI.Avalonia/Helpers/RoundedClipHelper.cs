using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace OnePointUI.Avalonia.Helpers;

/// <summary>
///     为 <see cref="Border" /> 应用与其 <see cref="Border.CornerRadius" /> 完全一致的圆角
///     <see cref="Visual.Clip" />，使子内容和背景模糊沿圆角弧线裁剪，而不是矩形边界。
/// </summary>
public static class RoundedClipHelper
{
    public static readonly AttachedProperty<bool> ClipToCornerRadiusProperty =
        AvaloniaProperty.RegisterAttached<Border, bool>("ClipToCornerRadius", typeof(RoundedClipHelper));

    static RoundedClipHelper()
    {
        ClipToCornerRadiusProperty.Changed.AddClassHandler<Border>(OnClipToCornerRadiusChanged);
    }

    public static bool GetClipToCornerRadius(Border element)
    {
        return element.GetValue(ClipToCornerRadiusProperty);
    }

    public static void SetClipToCornerRadius(Border element, bool value)
    {
        element.SetValue(ClipToCornerRadiusProperty, value);
    }

    private static void OnClipToCornerRadiusChanged(Border border, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.OldValue is true)
        {
            border.PropertyChanged -= OnBorderPropertyChanged;
            border.AttachedToVisualTree -= OnBorderAttachedToVisualTree;
            border.ClearValue(Visual.ClipProperty);
        }

        if (args.NewValue is true)
        {
            border.PropertyChanged += OnBorderPropertyChanged;
            border.AttachedToVisualTree += OnBorderAttachedToVisualTree;
            UpdateClip(border);
        }
    }

    private static void OnBorderAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is Border border)
            UpdateClip(border);
    }

    private static void OnBorderPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (sender is not Border border)
            return;

        // Clip geometry uses local size, independent of the border's position.
        // Skip position-only Bounds updates (e.g. scrolling or container moves).
        if (change.Property == Visual.BoundsProperty)
        {
            if (change.GetOldValue<Rect>().Size != change.GetNewValue<Rect>().Size)
                UpdateClip(border);
        }
        else if (change.Property == Border.CornerRadiusProperty)
        {
            if (change.GetOldValue<CornerRadius>() != change.GetNewValue<CornerRadius>())
                UpdateClip(border);
        }
    }

    private static void UpdateClip(Border border)
    {
        var size = border.Bounds.Size;
        var cornerRadius = border.CornerRadius;

        if (border.Clip is RectangleGeometry existingRect &&
            size.Width > 0 &&
            size.Height > 0 &&
            cornerRadius.TopLeft == cornerRadius.TopRight &&
            cornerRadius.TopRight == cornerRadius.BottomRight &&
            cornerRadius.BottomRight == cornerRadius.BottomLeft &&
            double.IsFinite(cornerRadius.TopLeft) &&
            cornerRadius.TopLeft > 0)
        {
            var clampedRadius = Math.Min(cornerRadius.TopLeft, Math.Min(size.Width, size.Height) / 2.0);
            if (existingRect.Rect == new Rect(0, 0, size.Width, size.Height) &&
                existingRect.RadiusX == clampedRadius &&
                existingRect.RadiusY == clampedRadius)
            {
                return;
            }
        }

        var clip = GeometryHelper.CreateRoundedClipGeometry(size, cornerRadius);
        if (clip is null && border.Clip is null)
            return;

        border.Clip = clip;
    }
}
