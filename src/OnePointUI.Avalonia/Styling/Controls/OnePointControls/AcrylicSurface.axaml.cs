using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using OnePointUI.Avalonia.Helpers;

namespace OnePointUI.Avalonia.Styling.Controls.OnePointControls;

public enum AcrylicVariant
{
    Pane,
    Flyout,
    Card,
    Subtle
}

/// <summary>
///     基于 <see cref="Visual.BackdropEffect" /> 的 Fluent Design 半透明表面。
///     外层阴影与圆角裁剪的背景模糊层相互独立，背景效果关闭时自动回退为不透明表面。
/// </summary>
[TemplatePart("PART_BackdropBorder", typeof(Border))]
[PseudoClasses(":pane", ":flyout", ":card", ":subtle", ":backdrop-enabled", ":backdrop-fallback", ":volatile-cache", ":shadow")]
public partial class AcrylicSurface : ContentControl
{
    public static readonly StyledProperty<AcrylicVariant> VariantProperty =
        AvaloniaProperty.Register<AcrylicSurface, AcrylicVariant>(nameof(Variant), AcrylicVariant.Pane);

    public static readonly StyledProperty<bool> IsBackdropEnabledProperty =
        AvaloniaProperty.Register<AcrylicSurface, bool>(nameof(IsBackdropEnabled), true);

    /// <summary>
    ///     为 null 时，<see cref="AcrylicVariant.Flyout" /> 与 <see cref="AcrylicVariant.Subtle" /> 使用 Volatile 缓存，
    ///     <see cref="AcrylicVariant.Pane" /> 与 <see cref="AcrylicVariant.Card" /> 使用 Retained 缓存。
    ///     当此表面位于祖先的 <see cref="Visual.Effect" />、<see cref="Visual.OpacityMask" /> 或动画化的弹层过渡之下时，应设为 <c>true</c>。
    /// </summary>
    public static readonly StyledProperty<bool?> UseVolatileCacheProperty =
        AvaloniaProperty.Register<AcrylicSurface, bool?>(nameof(UseVolatileCache));

    /// <summary>
    ///     为 null 时，<see cref="AcrylicVariant.Flyout" /> 自动显示高度阴影。
    /// </summary>
    public static readonly StyledProperty<bool?> ShowElevationShadowProperty =
        AvaloniaProperty.Register<AcrylicSurface, bool?>(nameof(ShowElevationShadow));

    public static readonly StyledProperty<IEffect?> BlurEffectProperty =
        AvaloniaProperty.Register<AcrylicSurface, IEffect?>(nameof(BlurEffect));

    public static readonly StyledProperty<IBrush?> TintBrushProperty =
        AvaloniaProperty.Register<AcrylicSurface, IBrush?>(nameof(TintBrush));

    public static readonly StyledProperty<IBrush?> FallbackBrushProperty =
        AvaloniaProperty.Register<AcrylicSurface, IBrush?>(nameof(FallbackBrush));

    public static readonly StyledProperty<double> TintOpacityProperty =
        AvaloniaProperty.Register<AcrylicSurface, double>(nameof(TintOpacity), 1d);

    public static readonly StyledProperty<BoxShadows> ElevationShadowProperty =
        AvaloniaProperty.Register<AcrylicSurface, BoxShadows>(nameof(ElevationShadow));

    public static readonly StyledProperty<IBrush?> SpecularBorderBrushProperty =
        AvaloniaProperty.Register<AcrylicSurface, IBrush?>(nameof(SpecularBorderBrush));

    public static readonly StyledProperty<IBrush?> LuminosityBrushProperty =
        AvaloniaProperty.Register<AcrylicSurface, IBrush?>(nameof(LuminosityBrush));

    public static readonly StyledProperty<IBrush?> SheenBrushProperty =
        AvaloniaProperty.Register<AcrylicSurface, IBrush?>(nameof(SheenBrush));

    public static readonly StyledProperty<bool> IsRevealEnabledProperty =
        AvaloniaProperty.Register<AcrylicSurface, bool>(nameof(IsRevealEnabled));

    public static readonly StyledProperty<RevealHighlightMode> RevealModeProperty =
        AvaloniaProperty.Register<AcrylicSurface, RevealHighlightMode>(
            nameof(RevealMode), RevealHighlightMode.BorderAndHover);

    public static readonly StyledProperty<RevealHighlightTone> RevealToneProperty =
        AvaloniaProperty.Register<AcrylicSurface, RevealHighlightTone>(
            nameof(RevealTone), RevealHighlightTone.Standard);

    private bool _isInNativePopupRoot;
    private Border? _backdropBorder;
    private Size _lastBackdropClipSize;
    private CornerRadius _lastBackdropClipCornerRadius;
    private bool _hasBackdropClipState;

    public AcrylicVariant Variant
    {
        get => GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    public bool IsBackdropEnabled
    {
        get => GetValue(IsBackdropEnabledProperty);
        set => SetValue(IsBackdropEnabledProperty, value);
    }

    public bool? UseVolatileCache
    {
        get => GetValue(UseVolatileCacheProperty);
        set => SetValue(UseVolatileCacheProperty, value);
    }

    public bool? ShowElevationShadow
    {
        get => GetValue(ShowElevationShadowProperty);
        set => SetValue(ShowElevationShadowProperty, value);
    }

    public IEffect? BlurEffect
    {
        get => GetValue(BlurEffectProperty);
        set => SetValue(BlurEffectProperty, value);
    }

    public IBrush? TintBrush
    {
        get => GetValue(TintBrushProperty);
        set => SetValue(TintBrushProperty, value);
    }

    public IBrush? FallbackBrush
    {
        get => GetValue(FallbackBrushProperty);
        set => SetValue(FallbackBrushProperty, value);
    }

    public double TintOpacity
    {
        get => GetValue(TintOpacityProperty);
        set => SetValue(TintOpacityProperty, value);
    }

    public BoxShadows ElevationShadow
    {
        get => GetValue(ElevationShadowProperty);
        set => SetValue(ElevationShadowProperty, value);
    }

    public IBrush? SpecularBorderBrush
    {
        get => GetValue(SpecularBorderBrushProperty);
        set => SetValue(SpecularBorderBrushProperty, value);
    }

    public IBrush? LuminosityBrush
    {
        get => GetValue(LuminosityBrushProperty);
        set => SetValue(LuminosityBrushProperty, value);
    }

    public IBrush? SheenBrush
    {
        get => GetValue(SheenBrushProperty);
        set => SetValue(SheenBrushProperty, value);
    }

    public bool IsRevealEnabled
    {
        get => GetValue(IsRevealEnabledProperty);
        set => SetValue(IsRevealEnabledProperty, value);
    }

    public RevealHighlightMode RevealMode
    {
        get => GetValue(RevealModeProperty);
        set => SetValue(RevealModeProperty, value);
    }

    public RevealHighlightTone RevealTone
    {
        get => GetValue(RevealToneProperty);
        set => SetValue(RevealToneProperty, value);
    }

    public AcrylicSurface()
    {
        UpdatePseudoClasses();
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        if (_backdropBorder is not null)
        {
            _backdropBorder.PropertyChanged -= OnBackdropBorderPropertyChanged;
            _backdropBorder.Clip = null;
        }

        _backdropBorder = e.NameScope.Find<Border>("PART_BackdropBorder");
        _hasBackdropClipState = false;

        if (_backdropBorder is not null)
        {
            _backdropBorder.PropertyChanged += OnBackdropBorderPropertyChanged;
            UpdateBackdropClip(force: true);
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        // Visual.BackdropEffect samples only pixels inside the same TopLevel compositor surface.
        // A standalone native PopupRoot has nothing behind it, so fall back to an opaque Fluent surface.
        _isInNativePopupRoot = TopLevel.GetTopLevel(this) is PopupRoot;
        UpdatePseudoClasses();
        UpdateBackdropClip();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _isInNativePopupRoot = false;
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == VariantProperty ||
            change.Property == IsBackdropEnabledProperty ||
            change.Property == UseVolatileCacheProperty ||
            change.Property == ShowElevationShadowProperty)
        {
            UpdatePseudoClasses();
        }
        else if (change.Property == CornerRadiusProperty)
        {
            UpdateBackdropClip();
        }
    }

    private void OnBackdropBorderPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        // Clip geometry uses local size, independent of the border's position.
        // Skip position-only Bounds updates (e.g. scrolling or container moves).
        if (change.Property == BoundsProperty)
        {
            if (change.GetOldValue<Rect>().Size != change.GetNewValue<Rect>().Size)
                UpdateBackdropClip();
        }
        else if (change.Property == Border.CornerRadiusProperty)
        {
            UpdateBackdropClip();
        }
    }

    private void UpdateBackdropClip(bool force = false)
    {
        if (_backdropBorder is null)
            return;

        var size = _backdropBorder.Bounds.Size;
        var cornerRadius = _backdropBorder.CornerRadius;

        if (!force &&
            _hasBackdropClipState &&
            _lastBackdropClipSize == size &&
            _lastBackdropClipCornerRadius == cornerRadius)
        {
            return;
        }

        _lastBackdropClipSize = size;
        _lastBackdropClipCornerRadius = cornerRadius;
        _hasBackdropClipState = true;

        var clip = GeometryHelper.CreateRoundedClipGeometry(size, cornerRadius);
        if (clip is null && _backdropBorder.Clip is null)
            return;

        _backdropBorder.Clip = clip;
    }

    private void UpdatePseudoClasses()
    {
        var variant = Variant;
        PseudoClasses.Set(":pane", variant == AcrylicVariant.Pane);
        PseudoClasses.Set(":flyout", variant == AcrylicVariant.Flyout);
        PseudoClasses.Set(":card", variant == AcrylicVariant.Card);
        PseudoClasses.Set(":subtle", variant == AcrylicVariant.Subtle);

        var backdropEnabled = IsBackdropEnabled && !_isInNativePopupRoot;
        PseudoClasses.Set(":backdrop-enabled", backdropEnabled);
        PseudoClasses.Set(":backdrop-fallback", !backdropEnabled);

        var useVolatile = UseVolatileCache ?? variant is AcrylicVariant.Flyout or AcrylicVariant.Subtle;
        PseudoClasses.Set(":volatile-cache", useVolatile);

        var showShadow = ShowElevationShadow ?? variant == AcrylicVariant.Flyout;
        PseudoClasses.Set(":shadow", showShadow);
    }
}
