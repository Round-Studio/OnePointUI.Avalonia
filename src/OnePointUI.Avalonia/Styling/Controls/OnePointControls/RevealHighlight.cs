using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace OnePointUI.Avalonia.Styling.Controls.OnePointControls;

/// <summary>
///     选择渲染 Fluent Reveal 高亮的哪些部分。
/// </summary>
public enum RevealHighlightMode
{
    BorderAndHover,
    BorderOnly,
    HoverOnly,
    None
}

/// <summary>
///     选择 Fluent Reveal 高亮使用的配色。
/// </summary>
public enum RevealHighlightTone
{
    /// <summary>标准控件/卡片表面（深色为发光白，浅色为清晰描边 + 白色光泽）。</summary>
    Standard,

    /// <summary>主题色表面，如强调按钮或选中的切换按钮（闪烁白光）。</summary>
    Accent,

    /// <summary>较低强度的光晕，用于可点击的主卡片与轻量表面。</summary>
    Subtle
}

/// <summary>
///     附加属性：让任意 <see cref="Control" /> 加入窗口级的 Fluent Reveal 高亮
///     （随鼠标移动的邻近边框光 + 悬停聚光），或自定义/关闭控件模板内置的 Reveal。
/// </summary>
public static class RevealHighlight
{
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsEnabled", typeof(RevealHighlight));

    public static readonly AttachedProperty<bool> IsScopeProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsScope", typeof(RevealHighlight));

    public static readonly AttachedProperty<RevealHighlightMode> ModeProperty =
        AvaloniaProperty.RegisterAttached<Control, RevealHighlightMode>(
            "Mode", typeof(RevealHighlight), RevealHighlightMode.BorderAndHover);

    public static readonly AttachedProperty<RevealHighlightTone> ToneProperty =
        AvaloniaProperty.RegisterAttached<Control, RevealHighlightTone>(
            "Tone", typeof(RevealHighlight), RevealHighlightTone.Standard);

    public static readonly AttachedProperty<double> BorderLightRadiusProperty =
        AvaloniaProperty.RegisterAttached<Control, double>(
            "BorderLightRadius", typeof(RevealHighlight), 84d);

    public static readonly AttachedProperty<double> HoverLightRadiusProperty =
        AvaloniaProperty.RegisterAttached<Control, double>(
            "HoverLightRadius", typeof(RevealHighlight), 112d);

    public static readonly AttachedProperty<double> BorderThicknessProperty =
        AvaloniaProperty.RegisterAttached<Control, double>(
            "BorderThickness", typeof(RevealHighlight), 1.0d);

    public static readonly AttachedProperty<CornerRadius?> CornerRadiusProperty =
        AvaloniaProperty.RegisterAttached<Control, CornerRadius?>("CornerRadius", typeof(RevealHighlight));

    private static readonly AttachedProperty<AdornerAttachment?> AdornerAttachmentProperty =
        AvaloniaProperty.RegisterAttached<Control, AdornerAttachment?>(
            "AdornerAttachment",
            typeof(RevealHighlight));

    private static readonly AttachedProperty<RevealOverlay?> TemplateOverlayProperty =
        AvaloniaProperty.RegisterAttached<Control, RevealOverlay?>(
            "TemplateOverlay",
            typeof(RevealHighlight));

    private static readonly AttachedProperty<ScopeAttachment?> ScopeAttachmentProperty =
        AvaloniaProperty.RegisterAttached<Control, ScopeAttachment?>(
            "ScopeAttachment",
            typeof(RevealHighlight));

    static RevealHighlight()
    {
        IsEnabledProperty.Changed.AddClassHandler<Control>(OnIsEnabledChanged);
        IsScopeProperty.Changed.AddClassHandler<Control>(OnIsScopeChanged);
        ModeProperty.Changed.AddClassHandler<Control>(OnVisualOptionChanged);
        ToneProperty.Changed.AddClassHandler<Control>(OnVisualOptionChanged);
        BorderLightRadiusProperty.Changed.AddClassHandler<Control>(OnVisualOptionChanged);
        HoverLightRadiusProperty.Changed.AddClassHandler<Control>(OnVisualOptionChanged);
        BorderThicknessProperty.Changed.AddClassHandler<Control>(OnVisualOptionChanged);
        CornerRadiusProperty.Changed.AddClassHandler<Control>(OnVisualOptionChanged);
    }

    internal static void EnsureInitialized()
    {
        // Triggers static constructor to register class handlers before XAML parsing.
    }

    public static bool GetIsEnabled(Control element)
    {
        return element.GetValue(IsEnabledProperty);
    }

    /// <summary>
    ///     把浮层、抽屉、模态遮罩或通知宿主标记为独立的 Reveal 作用域。
    ///     鼠标在活动作用域内移动时不会点亮作用域外的控件；作用域的可见性或可命中性变化会立即熄灭残留高亮。
    /// </summary>
    public static bool GetIsScope(Control element)
    {
        return element.GetValue(IsScopeProperty);
    }

    public static RevealHighlightMode GetMode(Control element)
    {
        return element.GetValue(ModeProperty);
    }

    public static RevealHighlightTone GetTone(Control element)
    {
        return element.GetValue(ToneProperty);
    }

    public static double GetBorderLightRadius(Control element)
    {
        return element.GetValue(BorderLightRadiusProperty);
    }

    public static double GetHoverLightRadius(Control element)
    {
        return element.GetValue(HoverLightRadiusProperty);
    }

    public static double GetBorderThickness(Control element)
    {
        return element.GetValue(BorderThicknessProperty);
    }

    public static CornerRadius? GetCornerRadius(Control element)
    {
        return element.GetValue(CornerRadiusProperty);
    }

    public static void SetIsEnabled(Control element, bool value)
    {
        element.SetValue(IsEnabledProperty, value);
    }

    public static void SetIsScope(Control element, bool value)
    {
        element.SetValue(IsScopeProperty, value);
    }

    public static void SetMode(Control element, RevealHighlightMode value)
    {
        element.SetValue(ModeProperty, value);
    }

    public static void SetTone(Control element, RevealHighlightTone value)
    {
        element.SetValue(ToneProperty, value);
    }

    public static void SetBorderLightRadius(Control element, double value)
    {
        element.SetValue(BorderLightRadiusProperty, value);
    }

    public static void SetHoverLightRadius(Control element, double value)
    {
        element.SetValue(HoverLightRadiusProperty, value);
    }

    public static void SetBorderThickness(Control element, double value)
    {
        element.SetValue(BorderThicknessProperty, value);
    }

    public static void SetCornerRadius(Control element, CornerRadius? value)
    {
        element.SetValue(CornerRadiusProperty, value);
    }

    internal static void RegisterTemplateOverlay(Control host, RevealOverlay overlay)
    {
        // If an adorner was attached before the control's template applied, tear it down cleanly
        // so the built-in template overlay is the single renderer.
        if (host.GetValue(AdornerAttachmentProperty) is { } existingAdorner)
        {
            existingAdorner.Dispose();
            host.ClearValue(AdornerAttachmentProperty);
        }

        host.SetValue(TemplateOverlayProperty, overlay);
    }

    internal static void UnregisterTemplateOverlay(Control host, RevealOverlay overlay)
    {
        if (ReferenceEquals(host.GetValue(TemplateOverlayProperty), overlay))
            host.ClearValue(TemplateOverlayProperty);
    }

    private static void OnIsEnabledChanged(Control control, AvaloniaPropertyChangedEventArgs args)
    {
        if (control.GetValue(TemplateOverlayProperty) is { } templateOverlay)
        {
            templateOverlay.NotifyHostOptionsChanged();
            return;
        }

        if (args.NewValue is true)
        {
            if (control.GetValue(AdornerAttachmentProperty) is null)
                control.SetValue(AdornerAttachmentProperty, new AdornerAttachment(control));
        }
        else if (control.GetValue(AdornerAttachmentProperty) is { } attachment)
        {
            attachment.Dispose();
            control.ClearValue(AdornerAttachmentProperty);
        }
    }

    private static void OnIsScopeChanged(Control control, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.NewValue is true)
        {
            if (control.GetValue(ScopeAttachmentProperty) is null)
                control.SetValue(ScopeAttachmentProperty, new ScopeAttachment(control));
        }
        else if (control.GetValue(ScopeAttachmentProperty) is { } attachment)
        {
            attachment.Dispose();
            control.ClearValue(ScopeAttachmentProperty);
        }
    }

    private static void OnVisualOptionChanged(Control control, AvaloniaPropertyChangedEventArgs args)
    {
        if (control.GetValue(TemplateOverlayProperty) is { } templateOverlay)
        {
            templateOverlay.NotifyHostOptionsChanged();
            return;
        }

        control.GetValue(AdornerAttachmentProperty)?.SyncOverlay();
    }

    private sealed class ScopeAttachment : IDisposable
    {
        private readonly Control _control;
        private TopLevel? _topLevel;
        private bool _disposed;

        public ScopeAttachment(Control control)
        {
            _control = control;
            _control.AttachedToVisualTree += OnAttachedToVisualTree;
            _control.DetachedFromVisualTree += OnDetachedFromVisualTree;
            _control.PropertyChanged += OnPropertyChanged;

            if (_control.IsAttachedToVisualTree())
            {
                _topLevel = TopLevel.GetTopLevel(_control);
                NotifyScopeChanged();
            }
        }

        private void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
        {
            if (_disposed)
                return;

            _topLevel = TopLevel.GetTopLevel(_control) ?? e.RootVisual as TopLevel;
            if (_control.IsVisible && _control.IsHitTestVisible)
                NotifyScopeChanged();
        }

        private void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
        {
            var topLevel = _topLevel ?? e.RootVisual as TopLevel;
            _topLevel = null;
            if (topLevel is not null)
                RevealOverlay.NotifyScopeChanged(topLevel);
        }

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (_disposed)
                return;

            if (e.Property == Visual.IsVisibleProperty ||
                e.Property == InputElement.IsHitTestVisibleProperty)
            {
                NotifyScopeChanged();
            }
        }

        private void NotifyScopeChanged()
        {
            var topLevel = _topLevel ?? TopLevel.GetTopLevel(_control);
            if (topLevel is not null)
            {
                _topLevel = topLevel;
                RevealOverlay.NotifyScopeChanged(topLevel);
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _control.AttachedToVisualTree -= OnAttachedToVisualTree;
            _control.DetachedFromVisualTree -= OnDetachedFromVisualTree;
            _control.PropertyChanged -= OnPropertyChanged;

            var topLevel = _topLevel ?? TopLevel.GetTopLevel(_control);
            _topLevel = null;
            if (topLevel is not null)
                RevealOverlay.NotifyScopeChanged(topLevel);
        }
    }

    private sealed class AdornerAttachment : IDisposable
    {
        private readonly Control _target;
        private AdornerLayer? _layer;
        private RevealOverlay? _overlay;
        private bool _disposed;

        public AdornerAttachment(Control target)
        {
            _target = target;
            _target.AttachedToVisualTree += OnAttachedToVisualTree;
            _target.DetachedFromVisualTree += OnDetachedFromVisualTree;

            if (_target.IsAttachedToVisualTree())
                Attach();
        }

        public void SyncOverlay()
        {
            _overlay?.NotifyHostOptionsChanged();
        }

        private void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
        {
            if (!_disposed)
                Attach();
        }

        private void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
        {
            Detach();
        }

        private void Attach()
        {
            if (_overlay is not null || _target.GetValue(TemplateOverlayProperty) is not null)
                return;

            var layer = AdornerLayer.GetAdornerLayer(_target);
            if (layer is null)
                return;

            var overlay = RevealOverlay.CreateForAdornedTarget(_target);
            AdornerLayer.SetAdornedElement(overlay, _target);
            AdornerLayer.SetIsClipEnabled(overlay, true);

            layer.Children.Add(overlay);
            _layer = layer;
            _overlay = overlay;
        }

        private void Detach()
        {
            if (_overlay is not null && _layer is not null)
            {
                _layer.Children.Remove(_overlay);
                AdornerLayer.SetAdornedElement(_overlay, null);
            }

            _overlay = null;
            _layer = null;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _target.AttachedToVisualTree -= OnAttachedToVisualTree;
            _target.DetachedFromVisualTree -= OnDetachedFromVisualTree;
            Detach();
        }
    }
}
