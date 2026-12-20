using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using OnePointUI.Avalonia.Styling.Colors;
using OnePointUI.Avalonia.Styling.Effect;

namespace OnePointUI.Avalonia.Style.Core;

/// <summary>
///     主题管理器：负责加载主题色/中性色资源，并提供从一个主题色自动衍生完整调色板的能力
/// </summary>
public class ThemeManager
{
    /// <summary>
    ///     背景模糊效果开关对应的资源键。
    /// </summary>
    public const string BackdropEnabledKey = "BackdropIsEnabled";

    /// <summary>
    ///     面板/窗格类亚克力表面的背景模糊效果资源键。
    /// </summary>
    public const string BackdropAcrylicEffectKey = "BackdropAcrylicEffect";

    /// <summary>
    ///     弹出层亚克力表面的背景模糊效果资源键。
    /// </summary>
    public const string BackdropFlyoutEffectKey = "BackdropFlyoutEffect";

    /// <summary>
    ///     卡片亚克力表面的背景模糊效果资源键。
    /// </summary>
    public const string BackdropCardEffectKey = "BackdropCardEffect";

    /// <summary>
    ///     轻量亚克力表面的背景模糊效果资源键。
    /// </summary>
    public const string BackdropSubtleEffectKey = "BackdropSubtleEffect";

    /// <summary>
    ///     面板/窗格类亚克力表面的实际着色资源键（随主题与背景效果开关变化）。
    /// </summary>
    public const string EffectiveAcrylicSurfaceKey = "EffectiveAcrylicSurfaceBrush";

    /// <summary>
    ///     弹出层亚克力表面的实际着色资源键（随主题与背景效果开关变化）。
    /// </summary>
    public const string EffectiveAcrylicFlyoutKey = "EffectiveAcrylicFlyoutBrush";

    /// <summary>
    ///     卡片亚克力表面的实际着色资源键（随主题与背景效果开关变化）。
    /// </summary>
    public const string EffectiveAcrylicCardKey = "EffectiveAcrylicCardBrush";

    /// <summary>
    ///     轻量亚克力表面的实际着色资源键（随主题与背景效果开关变化）。
    /// </summary>
    public const string EffectiveAcrylicSubtleKey = "EffectiveAcrylicSubtleBrush";

    private static readonly IEffect DefaultAcrylicBlur = new BlurEffect { Radius = 32 }.ToImmutable();
    private static readonly IEffect DefaultFlyoutBlur = new BlurEffect { Radius = 28 }.ToImmutable();
    private static readonly IEffect DefaultCardBlur = new BlurEffect { Radius = 20 }.ToImmutable();
    private static readonly IEffect DefaultSubtleBlur = new BlurEffect { Radius = 16 }.ToImmutable();

    // 主题色文字的对比度基准底色
    private static readonly Color DarkCardBackdrop = Color.FromRgb(0x30, 0x30, 0x30);
    private static readonly Color LightCanvas = Color.FromRgb(0xF3, 0xF3, 0xF3);

    private static ThemeManager? _instance;
    public static ThemeVariant CurrentThemeVariant = ThemeVariant.Dark;
    public static Color AccentColor = Colors.Orange;

    /// <summary>
    ///     背景模糊效果是否开启（关闭后亚克力表面回退为不透明表面），通过 <see cref="SetEnableBackdropEffect" /> 修改。
    /// </summary>
    public static bool IsBackdropEffectEnabled { get; private set; } = true;

    private readonly Application _application;

    private bool _isApplyingThemeResources;
    private bool _isLoadingThemeColors;
    private bool _isUpdatingAccentColors;
    private bool _themeColorsLoaded;

    private ThemeManager(Application application)
    {
        Console.WriteLine(@"初始化主题");
        _application = application;
        Console.WriteLine(@"主题初始化完毕");
    }

    /// <summary>
    ///     检查ThemeManager是否已初始化
    /// </summary>
    public static bool IsInitialized => _instance != null;

    public static ThemeManager Instance
    {
        get
        {
            if (_instance == null)
                throw new InvalidOperationException("ThemeManager has not been initialized. Call Initialize first.");
            return _instance;
        }
    }

    /// <summary>
    ///     获取当前主题变体
    /// </summary>
    public ThemeVariant CurrentTheme => CurrentThemeVariant;

    public static void Initialize(Application application)
    {
        if (_instance != null) return;
        _instance = new ThemeManager(application);
    }

    /// <summary>
    ///     加载主题中性色资源（深/浅色），主题色资源在 <see cref="UpdateAccentColors" /> 中按需生成
    /// </summary>
    private void LoadThemeColors()
    {
        if (_isLoadingThemeColors) return;
        _isLoadingThemeColors = true;
        try
        {
            #region 深色主题

            // ==== 深色主题 ====
            var darkTheme = new ResourceDictionary();
            darkTheme["GeneralBorderBrush"] = new SolidColorBrush(Color.Parse("#0a0a0a"));
            darkTheme["GeneralBorderBrushOpacity"] = 0.45;
            darkTheme["MouseHighlightColor"] = new SolidColorBrush(Colors.Black);
            darkTheme["BaseColor"] = Color.Parse("#FF1B1B1B");
            darkTheme["HighColor"] = Color.Parse("#001B1B1B");

            // 填充
            darkTheme["SystemFillColorCriticalBrush"] = new SolidColorBrush(Color.Parse("#FF99A4"));
            darkTheme["SystemFillColorSuccessBrush"] = new SolidColorBrush(Color.Parse("#6CCB5F"));
            darkTheme["SystemFillColorCautionBrush"] = new SolidColorBrush(Color.Parse("#F7D154"));
            darkTheme["SystemFillColorNeutralBrush"] = new SolidColorBrush(Color.Parse("#C8C8C8"));

            // 背景与画布
            darkTheme["BackgroundBrush"] = new SolidColorBrush(Color.Parse("#1B1B1B"));
            darkTheme["BackgroundBrushOpacity"] = new SolidColorBrush(Color.Parse("#751B1B1B"));
            darkTheme["BackgroundSecondaryBrush"] = new SolidColorBrush(Color.Parse("#232323"));
            darkTheme["BackgroundSecondaryBrushOpacity"] = new SolidColorBrush(Color.Parse("#2d2d2d"));
            darkTheme["BackgroundTertiaryBrush"] = new SolidColorBrush(Color.Parse("#2C2C2C"));
            darkTheme["BackgroundHoverBrush"] = new SolidColorBrush(Color.Parse("#2F2F2F"));
            darkTheme["BackgroundSubtleBrush"] = new SolidColorBrush(Color.Parse("#1F1F1F"));

            // 前景/文字
            darkTheme["PrimaryForegroundBrush"] = new SolidColorBrush(Colors.White);
            darkTheme["PrimaryForegroundSecondaryBrush"] = new SolidColorBrush(Color.Parse("#D6D6D6"));
            darkTheme["PrimaryForegroundTertiaryBrush"] = new SolidColorBrush(Color.Parse("#9EFFFFFF"));
            darkTheme["PrimaryDisabledForegroundBrush"] = new SolidColorBrush(Color.Parse("#7A7A7A"));
            darkTheme["PrimaryDisabled2ForegroundBrush"] = new SolidColorBrush(Color.Parse("#A8A8A8"));
            darkTheme["PlaceholderForegroundBrush"] = new SolidColorBrush(Color.Parse("#9EFFFFFF"));
            darkTheme["FocusOuterBrush"] = new SolidColorBrush(Colors.White);
            darkTheme["FocusInnerBrush"] = new SolidColorBrush(Color.Parse("#B3000000"));

            // 主控件背景/边框
            darkTheme["PrimaryBackgroundBrush"] = new SolidColorBrush(Color.Parse("#2D2D2D"));
            darkTheme["PrimaryBackgroundOpacityBrush"] = new SolidColorBrush(Color.Parse("#2D2D2D50"));
            darkTheme["PrimaryBackgroundOverBrush"] = new SolidColorBrush(Color.Parse("#383838"));
            darkTheme["PrimaryBackgroundPressedBrush"] = new SolidColorBrush(Color.Parse("#1A1A1A"));
            darkTheme["PrimaryBorderBrush"] = new SolidColorBrush(Color.Parse("#3F3F3F"));
            darkTheme["PrimaryBorderHoverBrush"] = new SolidColorBrush(Color.Parse("#525252"));
            darkTheme["PrimaryBorderPressedBrush"] = new SolidColorBrush(Color.Parse("#2A2A2A"));
            darkTheme["PrimaryDisabledBackgroundBrush"] = new SolidColorBrush(Color.Parse("#262626"));
            darkTheme["PrimaryDisabledBorderBrush"] = new SolidColorBrush(Color.Parse("#333333"));
            darkTheme["PrimarySubtleBackgroundBrush"] = new SolidColorBrush(Color.Parse("#22FFFFFF"));

            // 阴影/光晕
            darkTheme["ShadowBrush"] = new SolidColorBrush(Color.Parse("#80000000"));
            darkTheme["GlowBrush"] = new SolidColorBrush(Color.Parse("#40000000"));

            // 控件外观：半透明表面（叠加在画布/卡片上的层级）
            darkTheme["SurfaceLayerAltBrush"] = new SolidColorBrush(Color.Parse("#FF272727"));
            darkTheme["SurfaceCardBrush"] = new SolidColorBrush(Color.Parse("#12FFFFFF"));
            darkTheme["SurfaceCardSecondaryBrush"] = new SolidColorBrush(Color.Parse("#0AFFFFFF"));
            darkTheme["SurfaceSubtleHoverBrush"] = new SolidColorBrush(Color.Parse("#0FFFFFFF"));
            darkTheme["SurfaceSubtlePressedBrush"] = new SolidColorBrush(Color.Parse("#09FFFFFF"));
            darkTheme["SurfaceControlBrush"] = new SolidColorBrush(Color.Parse("#0FFFFFFF"));
            darkTheme["SurfaceControlHoverBrush"] = new SolidColorBrush(Color.Parse("#16FFFFFF"));
            darkTheme["SurfaceControlPressedBrush"] = new SolidColorBrush(Color.Parse("#08FFFFFF"));
            darkTheme["AccentBackgroundDisabledBrush"] = new SolidColorBrush(Color.Parse("#484848"));
            darkTheme["SurfaceControlDisabledBrush"] = new SolidColorBrush(Color.Parse("#0BFFFFFF"));
            darkTheme["SurfaceControlInputActiveBrush"] = new SolidColorBrush(Color.Parse("#B31E1E1E"));
            darkTheme["SurfaceSmokeBrush"] = new SolidColorBrush(Color.Parse("#66000000"));
            darkTheme["PrimarySubtleBackgroundHoverBrush"] = new SolidColorBrush(Color.Parse("#26FFFFFF"));

            // 控件外观：描边
            darkTheme["CardStrokeBrush"] = new SolidColorBrush(Color.Parse("#14FFFFFF"));
            darkTheme["DividerStrokeBrush"] = new SolidColorBrush(Color.Parse("#15FFFFFF"));
            darkTheme["ControlStrokeBrush"] = new SolidColorBrush(Color.Parse("#12FFFFFF"));
            darkTheme["ControlStrongStrokeBrush"] = new SolidColorBrush(Color.Parse("#8BFFFFFF"));
            darkTheme["SurfaceFlyoutStrokeBrush"] = CreateVerticalGradient(
                ("#26FFFFFF", 0), ("#16FFFFFF", 0.2), ("#12FFFFFF", 1));

            // 控件外观：立体描边（自上而下渐变）
            darkTheme["ControlElevationBorderBrush"] = CreateVerticalGradient(
                ("#18FFFFFF", 0), ("#0FFFFFFF", 0.16), ("#0FFFFFFF", 1));
            darkTheme["ControlElevationBorderHoverBrush"] = CreateVerticalGradient(
                ("#22FFFFFF", 0), ("#15FFFFFF", 0.16), ("#15FFFFFF", 1));
            darkTheme["CircleElevationBorderBrush"] = CreateVerticalGradient(
                ("#24FFFFFF", 0), ("#14FFFFFF", 0.5), ("#14FFFFFF", 1));

            // 控件外观：阴影
            darkTheme["CardShadow"] = BoxShadows.Parse("0 2 4 0 #26000000");
            darkTheme["FlyoutShadow"] = BoxShadows.Parse("0 8 16 0 #42000000, 0 2 4 0 #26000000");

            // 控件外观：亚克力表面（着色层 / 不透明回退 / 亮度层）
            darkTheme["AcrylicSurfaceBrush"] = new SolidColorBrush(Color.Parse("#C4242424"));
            darkTheme["AcrylicSurfaceFallbackBrush"] = new SolidColorBrush(Color.Parse("#FF242424"));
            darkTheme["AcrylicFlyoutBrush"] = new SolidColorBrush(Color.Parse("#D82B2B2B"));
            darkTheme["AcrylicFlyoutFallbackBrush"] = new SolidColorBrush(Color.Parse("#FF2C2C2C"));
            darkTheme["AcrylicCardBrush"] = new SolidColorBrush(Color.Parse("#B02B2B2B"));
            darkTheme["AcrylicCardFallbackBrush"] = new SolidColorBrush(Color.Parse("#FF2B2B2B"));
            darkTheme["AcrylicSubtleBrush"] = new SolidColorBrush(Color.Parse("#99202020"));
            darkTheme["AcrylicSubtleFallbackBrush"] = new SolidColorBrush(Color.Parse("#FF202020"));
            darkTheme["AcrylicLuminositySurfaceBrush"] = new SolidColorBrush(Color.Parse("#33202020"));
            darkTheme["AcrylicLuminosityFlyoutBrush"] = new SolidColorBrush(Color.Parse("#40262626"));
            darkTheme["AcrylicLuminosityCardBrush"] = new SolidColorBrush(Color.Parse("#26242424"));
            darkTheme["AcrylicLuminositySubtleBrush"] = new SolidColorBrush(Color.Parse("#1A1A1A1A"));
            darkTheme["AcrylicSpecularBevelBrush"] = CreateVerticalGradient(
                ("#33FFFFFF", 0), ("#10FFFFFF", 0.08), ("#00FFFFFF", 0.35), ("#00000000", 1));
            darkTheme["AcrylicNoiseTintBrush"] = CreateDiagonalGradient(
                ("#0CFFFFFF", 0), ("#00FFFFFF", 0.5), ("#06FFFFFF", 1));

            // 控件外观：Reveal 高亮
            darkTheme["RevealBorderColor"] = Color.Parse("#38FFFFFF");
            darkTheme["RevealBorderMidColor"] = Color.Parse("#16FFFFFF");
            darkTheme["RevealHoverColor"] = Color.Parse("#0DFFFFFF");
            darkTheme["RevealHoverMidColor"] = Color.Parse("#04FFFFFF");
            darkTheme["RevealPressedColor"] = Color.Parse("#16FFFFFF");
            darkTheme["RevealAccentBorderColor"] = Color.Parse("#48FFFFFF");
            darkTheme["RevealAccentBorderMidColor"] = Color.Parse("#1AFFFFFF");
            darkTheme["RevealAccentHoverColor"] = Color.Parse("#14FFFFFF");
            darkTheme["RevealAccentHoverMidColor"] = Color.Parse("#05FFFFFF");
            darkTheme["RevealAccentPressedColor"] = Color.Parse("#1EFFFFFF");

            #endregion

            #region 浅色主题

            var lightTheme = new ResourceDictionary();
            lightTheme["GeneralBorderBrush"] = new SolidColorBrush(Color.Parse("#fbfbfb"));
            lightTheme["GeneralBorderBrushOpacity"] = 0.25;
            lightTheme["MouseHighlightColor"] = new SolidColorBrush(Colors.White);
            lightTheme["BaseColor"] = Color.Parse("#FFe8e8e7");
            lightTheme["HighColor"] = Color.Parse("#00e8e8e7");

            lightTheme["SystemFillColorCriticalBrush"] = new SolidColorBrush(Color.Parse("#C42B1C"));
            lightTheme["SystemFillColorSuccessBrush"] = new SolidColorBrush(Color.Parse("#0F7B0F"));
            lightTheme["SystemFillColorCautionBrush"] = new SolidColorBrush(Color.Parse("#9D5D00"));
            lightTheme["SystemFillColorNeutralBrush"] = new SolidColorBrush(Color.Parse("#5A5A5A"));

            lightTheme["BackgroundBrush"] = new SolidColorBrush(Color.Parse("#e8e8e7"));
            lightTheme["BackgroundBrushOpacity"] = new SolidColorBrush(Color.Parse("#85f4f4f4"));
            lightTheme["BackgroundSecondaryBrushOpacity"] = new SolidColorBrush(Color.Parse("#e9e9e9"));
            lightTheme["BackgroundSecondaryBrush"] = new SolidColorBrush(Color.Parse("#FFFFFF"));
            lightTheme["BackgroundTertiaryBrush"] = new SolidColorBrush(Color.Parse("#EFEFEF"));
            lightTheme["BackgroundHoverBrush"] = new SolidColorBrush(Color.Parse("#EDEDED"));
            lightTheme["BackgroundSubtleBrush"] = new SolidColorBrush(Color.Parse("#FAFAFA"));

            lightTheme["PrimaryForegroundBrush"] = new SolidColorBrush(Colors.Black);
            lightTheme["PrimaryForegroundSecondaryBrush"] = new SolidColorBrush(Color.Parse("#404040"));
            lightTheme["PrimaryForegroundTertiaryBrush"] = new SolidColorBrush(Color.Parse("#8A000000"));
            lightTheme["PrimaryDisabledForegroundBrush"] = new SolidColorBrush(Color.Parse("#A8A8A8"));
            lightTheme["PrimaryDisabled2ForegroundBrush"] = new SolidColorBrush(Color.Parse("#7C7C7C"));
            lightTheme["PlaceholderForegroundBrush"] = new SolidColorBrush(Color.Parse("#8A000000"));
            lightTheme["FocusOuterBrush"] = new SolidColorBrush(Color.Parse("#E4000000"));
            lightTheme["FocusInnerBrush"] = new SolidColorBrush(Color.Parse("#B3FFFFFF"));

            lightTheme["PrimaryBackgroundBrush"] = new SolidColorBrush(Color.Parse("#F0F0F0"));
            lightTheme["PrimaryBackgroundOverBrush"] = new SolidColorBrush(Color.Parse("#E6E6E6"));
            lightTheme["PrimaryBackgroundPressedBrush"] = new SolidColorBrush(Color.Parse("#D8D8D8"));
            lightTheme["PrimaryBorderBrush"] = new SolidColorBrush(Color.Parse("#D4D4D4"));
            lightTheme["PrimaryBorderHoverBrush"] = new SolidColorBrush(Color.Parse("#BDBDBD"));
            lightTheme["PrimaryBorderPressedBrush"] = new SolidColorBrush(Color.Parse("#C4C4C4"));
            lightTheme["PrimaryDisabledBackgroundBrush"] = new SolidColorBrush(Color.Parse("#F5F5F5"));
            lightTheme["PrimaryDisabledBorderBrush"] = new SolidColorBrush(Color.Parse("#E2E2E2"));
            lightTheme["PrimarySubtleBackgroundBrush"] = new SolidColorBrush(Color.Parse("#10000000"));

            lightTheme["ShadowBrush"] = new SolidColorBrush(Color.Parse("#33000000"));
            lightTheme["GlowBrush"] = new SolidColorBrush(Color.Parse("#22000000"));

            // 控件外观：半透明表面（叠加在画布/卡片上的层级）
            lightTheme["SurfaceLayerAltBrush"] = new SolidColorBrush(Color.Parse("#FFF9F9F9"));
            lightTheme["SurfaceCardBrush"] = new SolidColorBrush(Color.Parse("#CCFFFFFF"));
            lightTheme["SurfaceCardSecondaryBrush"] = new SolidColorBrush(Color.Parse("#80F6F6F6"));
            lightTheme["SurfaceSubtleHoverBrush"] = new SolidColorBrush(Color.Parse("#0A000000"));
            lightTheme["SurfaceSubtlePressedBrush"] = new SolidColorBrush(Color.Parse("#06000000"));
            lightTheme["SurfaceControlBrush"] = new SolidColorBrush(Color.Parse("#B3FFFFFF"));
            lightTheme["SurfaceControlHoverBrush"] = new SolidColorBrush(Color.Parse("#80F9F9F9"));
            lightTheme["SurfaceControlPressedBrush"] = new SolidColorBrush(Color.Parse("#4DF9F9F9"));
            lightTheme["AccentBackgroundDisabledBrush"] = new SolidColorBrush(Color.Parse("#D0D0D0"));
            lightTheme["SurfaceControlDisabledBrush"] = new SolidColorBrush(Color.Parse("#4DF9F9F9"));
            lightTheme["SurfaceControlInputActiveBrush"] = new SolidColorBrush(Colors.White);
            lightTheme["SurfaceSmokeBrush"] = new SolidColorBrush(Color.Parse("#4D000000"));
            lightTheme["PrimarySubtleBackgroundHoverBrush"] = new SolidColorBrush(Color.Parse("#1F000000"));

            // 控件外观：描边
            lightTheme["CardStrokeBrush"] = new SolidColorBrush(Color.Parse("#0F000000"));
            lightTheme["DividerStrokeBrush"] = new SolidColorBrush(Color.Parse("#0F000000"));
            lightTheme["ControlStrokeBrush"] = new SolidColorBrush(Color.Parse("#0F000000"));
            lightTheme["ControlStrongStrokeBrush"] = new SolidColorBrush(Color.Parse("#72000000"));
            lightTheme["SurfaceFlyoutStrokeBrush"] = CreateVerticalGradient(
                ("#14000000", 0), ("#18000000", 0.85), ("#24000000", 1));

            // 控件外观：立体描边（自上而下渐变）
            lightTheme["ControlElevationBorderBrush"] = CreateVerticalGradient(
                ("#0D000000", 0), ("#0D000000", 0.86), ("#22000000", 1));
            lightTheme["ControlElevationBorderHoverBrush"] = CreateVerticalGradient(
                ("#12000000", 0), ("#12000000", 0.86), ("#2B000000", 1));
            lightTheme["CircleElevationBorderBrush"] = CreateVerticalGradient(
                ("#0F000000", 0), ("#16000000", 0.5), ("#2E000000", 1));

            // 控件外观：阴影
            lightTheme["CardShadow"] = BoxShadows.Parse("0 2 4 0 #0A000000");
            lightTheme["FlyoutShadow"] = BoxShadows.Parse("0 8 16 0 #24000000, 0 2 4 0 #14000000");

            // 控件外观：亚克力表面（着色层 / 不透明回退 / 亮度层）
            lightTheme["AcrylicSurfaceBrush"] = new SolidColorBrush(Color.Parse("#C4F9F9F9"));
            lightTheme["AcrylicSurfaceFallbackBrush"] = new SolidColorBrush(Color.Parse("#FFF9F9F9"));
            lightTheme["AcrylicFlyoutBrush"] = new SolidColorBrush(Color.Parse("#D8FCFCFC"));
            lightTheme["AcrylicFlyoutFallbackBrush"] = new SolidColorBrush(Color.Parse("#FFFCFCFC"));
            lightTheme["AcrylicCardBrush"] = new SolidColorBrush(Color.Parse("#B8FFFFFF"));
            lightTheme["AcrylicCardFallbackBrush"] = new SolidColorBrush(Colors.White);
            lightTheme["AcrylicSubtleBrush"] = new SolidColorBrush(Color.Parse("#9CF5F5F5"));
            lightTheme["AcrylicSubtleFallbackBrush"] = new SolidColorBrush(Color.Parse("#FFF5F5F5"));
            lightTheme["AcrylicLuminositySurfaceBrush"] = new SolidColorBrush(Color.Parse("#4DFBFBFB"));
            lightTheme["AcrylicLuminosityFlyoutBrush"] = new SolidColorBrush(Color.Parse("#59FFFFFF"));
            lightTheme["AcrylicLuminosityCardBrush"] = new SolidColorBrush(Color.Parse("#3DFFFFFF"));
            lightTheme["AcrylicLuminositySubtleBrush"] = new SolidColorBrush(Color.Parse("#26FFFFFF"));
            lightTheme["AcrylicSpecularBevelBrush"] = CreateVerticalGradient(
                ("#B8FFFFFF", 0), ("#38FFFFFF", 0.08), ("#00FFFFFF", 0.35), ("#00000000", 1));
            lightTheme["AcrylicNoiseTintBrush"] = CreateDiagonalGradient(
                ("#2BFFFFFF", 0), ("#00FFFFFF", 0.5), ("#14FFFFFF", 1));

            // 控件外观：Reveal 高亮
            lightTheme["RevealBorderColor"] = Color.Parse("#24000000");
            lightTheme["RevealBorderMidColor"] = Color.Parse("#0E000000");
            lightTheme["RevealHoverColor"] = Color.Parse("#140078D4");
            lightTheme["RevealHoverMidColor"] = Color.Parse("#060078D4");
            lightTheme["RevealPressedColor"] = Color.Parse("#1E0078D4");
            lightTheme["RevealAccentBorderColor"] = Color.Parse("#48FFFFFF");
            lightTheme["RevealAccentBorderMidColor"] = Color.Parse("#1AFFFFFF");
            lightTheme["RevealAccentHoverColor"] = Color.Parse("#16FFFFFF");
            lightTheme["RevealAccentHoverMidColor"] = Color.Parse("#06FFFFFF");
            lightTheme["RevealAccentPressedColor"] = Color.Parse("#1EFFFFFF");

            #endregion

            // 将主题资源添加到应用程序资源中
            _application.Resources["DarkTheme"] = darkTheme;
            _application.Resources["LightTheme"] = lightTheme;

            LoadControlResources();
            _themeColorsLoaded = true;
        }
        finally
        {
            _isLoadingThemeColors = false;
        }
    }

    /// <summary>
    ///     创建自上而下的线性渐变画笔
    /// </summary>
    private static LinearGradientBrush CreateVerticalGradient(params (string Color, double Offset)[] stops)
    {
        return CreateGradient(new RelativePoint(0.5, 0, RelativeUnit.Relative),
            new RelativePoint(0.5, 1, RelativeUnit.Relative), stops);
    }

    /// <summary>
    ///     创建从左上到右下的线性渐变画笔
    /// </summary>
    private static LinearGradientBrush CreateDiagonalGradient(params (string Color, double Offset)[] stops)
    {
        return CreateGradient(new RelativePoint(0, 0, RelativeUnit.Relative),
            new RelativePoint(1, 1, RelativeUnit.Relative), stops);
    }

    private static LinearGradientBrush CreateGradient(
        RelativePoint startPoint,
        RelativePoint endPoint,
        params (string Color, double Offset)[] stops)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = startPoint,
            EndPoint = endPoint
        };

        foreach (var (color, offset) in stops)
            brush.GradientStops.Add(new GradientStop(Color.Parse(color), offset));

        return brush;
    }

    /// <summary>
    ///     加载与主题明暗无关的控件外观资源（背景模糊效果、字号等默认值）
    /// </summary>
    private void LoadControlResources()
    {
        _application.Resources["CaptionFontSize"] = 12d;
        _application.Resources[BackdropAcrylicEffectKey] = new BlurEffect { Radius = 32 }.ToImmutable();
        _application.Resources[BackdropFlyoutEffectKey] = new BlurEffect { Radius = 28 }.ToImmutable();
        _application.Resources[BackdropCardEffectKey] = new BlurEffect { Radius = 20 }.ToImmutable();
        _application.Resources[BackdropSubtleEffectKey] = new BlurEffect { Radius = 16 }.ToImmutable();
        UpdateBackdropEffect();
    }

    /// <summary>
    ///     开启/关闭背景模糊效果；关闭后亚克力表面回退为不透明表面
    /// </summary>
    public void SetEnableBackdropEffect(bool value)
    {
        if (IsBackdropEffectEnabled == value)
            return;

        IsBackdropEffectEnabled = value;
        UpdateBackdropEffect();
    }

    private void UpdateBackdropEffect()
    {
        var enabled = IsBackdropEffectEnabled;
        _application.Resources[BackdropEnabledKey] = enabled;
        _application.Resources[BackdropAcrylicEffectKey] = enabled ? DefaultAcrylicBlur : null;
        _application.Resources[BackdropFlyoutEffectKey] = enabled ? DefaultFlyoutBlur : null;
        _application.Resources[BackdropCardEffectKey] = enabled ? DefaultCardBlur : null;
        _application.Resources[BackdropSubtleEffectKey] = enabled ? DefaultSubtleBlur : null;
        UpdateEffectiveAcrylicBrushes();
    }

    /// <summary>
    ///     按当前主题与背景效果开关刷新亚克力表面的实际着色
    /// </summary>
    private void UpdateEffectiveAcrylicBrushes()
    {
        var isDark = CurrentThemeVariant == ThemeVariant.Dark;
        var enabled = IsBackdropEffectEnabled;

        _application.Resources[EffectiveAcrylicSurfaceKey] = isDark
            ? new SolidColorBrush(Color.Parse(enabled ? "#C4242424" : "#FF242424"))
            : new SolidColorBrush(Color.Parse(enabled ? "#C4F9F9F9" : "#FFF9F9F9"));
        _application.Resources[EffectiveAcrylicFlyoutKey] = isDark
            ? new SolidColorBrush(Color.Parse(enabled ? "#D82B2B2B" : "#FF2C2C2C"))
            : new SolidColorBrush(Color.Parse(enabled ? "#D8FCFCFC" : "#FFFCFCFC"));
        _application.Resources[EffectiveAcrylicCardKey] = isDark
            ? new SolidColorBrush(Color.Parse(enabled ? "#B02B2B2B" : "#FF2B2B2B"))
            : new SolidColorBrush(Color.Parse(enabled ? "#B8FFFFFF" : "#FFFFFFFF"));
        _application.Resources[EffectiveAcrylicSubtleKey] = isDark
            ? new SolidColorBrush(Color.Parse(enabled ? "#99202020" : "#FF202020"))
            : new SolidColorBrush(Color.Parse(enabled ? "#9CF5F5F5" : "#FFF5F5F5"));
    }

    /// <summary>
    ///     切换主题（深色/浅色）
    /// </summary>
    public void SetThemeModel(ThemeVariant theme)
    {
        SetTheme(theme);
    }

    /// <summary>
    ///     设置主题（深色/浅色）
    /// </summary>
    /// <param name="themeVariant">主题变体</param>
    public void SetTheme(ThemeVariant themeVariant)
    {
        CurrentThemeVariant = themeVariant;
        _application.RequestedThemeVariant = themeVariant;
        SkiaEffect.UpdateColor();
        ApplyThemeResources();
    }

    public void SetAccentColor(Color color)
    {
        SkiaEffect.UpdateColor();
        AccentColor = color;
        if (!_isUpdatingAccentColors) UpdateAccentColors();
    }

    private void ApplyThemeResources()
    {
        if (_isApplyingThemeResources) return;
        _isApplyingThemeResources = true;
        try
        {
            if (!_themeColorsLoaded) LoadThemeColors();

            var themeDictKey = CurrentThemeVariant == ThemeVariant.Dark ? "DarkTheme" : "LightTheme";
            if (_application.Resources.TryGetValue(themeDictKey, out var themeDict) &&
                themeDict is ResourceDictionary resourceDict)
            {
                foreach (var key in resourceDict.Keys) _application.Resources[key] = resourceDict[key];
                UpdateAccentColors();
            }
        }
        finally
        {
            _isApplyingThemeResources = false;
        }
    }

    /// <summary>
    ///     根据当前 <see cref="AccentColor" /> 重新生成所有主题色画笔
    /// </summary>
    private void UpdateAccentColors()
    {
        if (_isUpdatingAccentColors) return;
        _isUpdatingAccentColors = true;
        try
        {
            var isDark = CurrentThemeVariant == ThemeVariant.Dark;
            var accent = AccentColor;
            var luminance = accent.GetLuminance();

            // 主色及其明度变化
            var lighter = accent.Lighten(0.35);
            var light = accent.Lighten(0.18);
            var dark = accent.Darken(0.18);
            var darker = accent.Darken(0.35);
            var darkest = accent.Darken(0.55);

            // Hover/Pressed：在深色主题中变亮，在浅色主题中变暗
            var hover = isDark ? accent.Lighten(0.12) : accent.Darken(0.08);
            var pressed = isDark ? accent.Lighten(0.20) : accent.Darken(0.16);

            // 边框色：在深色主题中变暗，在浅色主题中变暗（保持一致）
            var border = isDark ? accent.Darken(0.25) : accent.Darken(0.15);
            var borderHover = isDark ? accent.Darken(0.15) : accent.Darken(0.05);

            // 前景/文字：基于主色亮度自适应
            var foreground = luminance > 0.6 ? Colors.Black : Colors.White;
            var foregroundSecondary = isDark
                ? accent.Lighten(0.25).WithAlpha(0.85)
                : accent.Darken(0.10).WithAlpha(0.85);

            // 微妙的背景（用作 selected/hover 底色）
            var subtle = accent.WithAlpha(isDark ? 0.18 : 0.12);
            var subtleHover = accent.WithAlpha(isDark ? 0.28 : 0.18);
            var subtlePressed = accent.WithAlpha(isDark ? 0.36 : 0.24);

            _application.Resources["AccentBackgroundBrush"] = new SolidColorBrush(accent);
            _application.Resources["AccentBackgroundHoverBrush"] = new SolidColorBrush(hover);
            _application.Resources["AccentBackgroundPressedBrush"] = new SolidColorBrush(pressed);
            _application.Resources["AccentBorderBrush"] = new SolidColorBrush(border);
            _application.Resources["AccentBorderHoverBrush"] = new SolidColorBrush(borderHover);
            _application.Resources["AccentForegroundBrush"] = new SolidColorBrush(foreground);
            _application.Resources["AccentForegroundSecondaryBrush"] = new SolidColorBrush(foregroundSecondary);

            _application.Resources["AccentLightBrush"] = new SolidColorBrush(light);
            _application.Resources["AccentLighterBrush"] = new SolidColorBrush(lighter);
            _application.Resources["AccentDarkBrush"] = new SolidColorBrush(dark);
            _application.Resources["AccentDarkerBrush"] = new SolidColorBrush(darker);
            _application.Resources["AccentDarkestBrush"] = new SolidColorBrush(darkest);

            _application.Resources["AccentSubtleBrush"] = new SolidColorBrush(subtle);
            _application.Resources["AccentSubtleHoverBrush"] = new SolidColorBrush(subtleHover);
            _application.Resources["AccentSubtlePressedBrush"] = new SolidColorBrush(subtlePressed);

            // 向后兼容：保留旧名称，等价映射到新画笔
            _application.Resources["AccentBackgroundOverBrush"] = new SolidColorBrush(pressed);

            // 主题色的半透明变体（用作输入框/文本的选区底色）
            var accentTransparent = accent.ToMoreTransparent();
            _application.Resources["AccentBackgroundOpacityBrush"] = new SolidColorBrush(accentTransparent);

            // 主题色表面的立体描边：顶部高光、底部阴影
            _application.Resources["AccentElevationBorderBrush"] = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0.5, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0.5, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.FromArgb(38, 255, 255, 255), 0),
                    new GradientStop(Color.FromArgb(26, 255, 255, 255), 0.88),
                    new GradientStop(Color.FromArgb(92, 0, 0, 0), 1)
                }
            }.ToImmutable();

            UpdateAccentTextBrushes(accent);
            UpdateEffectiveAcrylicBrushes();
        }
        finally
        {
            _isUpdatingAccentColors = false;
        }
    }

    /// <summary>
    ///     生成主题色文字及其悬停/按下/已访问变体，在当前主题的底色上保证可读对比度
    /// </summary>
    private void UpdateAccentTextBrushes(Color accent)
    {
        var opaqueAccent = Color.FromRgb(accent.R, accent.G, accent.B);

        Color text;
        Color hover;
        Color pressed;
        Color visited;

        if (CurrentThemeVariant == ThemeVariant.Dark)
        {
            // 深色：在深色卡片上保证 WCAG AA（>= 5.2:1），在深色画布上 >= 6.4:1
            text = EnsureContrastOnSurface(opaqueAccent, DarkCardBackdrop, 5.2, lighten: true);
            hover = ShiftLightness(text, +0.08, 0.96);
            pressed = EnsureContrastOnSurface(ShiftLightness(text, -0.06, 0.96), DarkCardBackdrop, 4.5, lighten: true);
            visited = ShiftLightness(text, +0.05, 0.96);
        }
        else
        {
            // 浅色：在浅色画布上保证 WCAG AA（>= 4.8:1），在浅色卡片上 >= 5.2:1
            text = EnsureContrastOnSurface(opaqueAccent, LightCanvas, 4.8, lighten: false);
            hover = ShiftLightness(text, -0.07, 0.92);
            pressed = ShiftLightness(text, -0.12, 0.92);
            visited = ShiftLightness(text, -0.09, 0.92);
        }

        _application.Resources["PrimaryAccentForegroundBrush"] = new SolidColorBrush(text);
        _application.Resources["PrimaryAccentForegroundHoverBrush"] = new SolidColorBrush(hover);
        _application.Resources["PrimaryAccentForegroundPressedBrush"] = new SolidColorBrush(pressed);
        _application.Resources["PrimaryAccentForegroundVisitedBrush"] = new SolidColorBrush(visited);
    }

    /// <summary>
    ///     若颜色在底色上的对比度不足，则沿提亮/压暗方向二分搜索一个刚好达标的颜色
    /// </summary>
    private static Color EnsureContrastOnSurface(Color color, Color surface, double targetContrast, bool lighten)
    {
        if (color.GetContrastRatio(surface) >= targetContrast)
            return color;

        var hsl = color.ToHsl();
        var lo = lighten ? hsl.L : 0.0;
        var hi = lighten ? 1.0 : hsl.L;
        var best = lighten ? Colors.White : Colors.Black;

        for (var i = 0; i < 24; i++)
        {
            var mid = (lo + hi) * 0.5;
            var candidate = new HslColor(1.0, hsl.H, hsl.S, mid).ToRgb();

            if (candidate.GetContrastRatio(surface) >= targetContrast)
            {
                best = candidate;
                if (lighten)
                    hi = mid;
                else
                    lo = mid;
            }
            else
            {
                if (lighten)
                    lo = mid;
                else
                    hi = mid;
            }
        }

        return best;
    }

    private static Color ShiftLightness(Color color, double delta, double maxLightness)
    {
        var hsl = color.ToHsl();
        var targetL = Math.Clamp(hsl.L + delta, 0.08, maxLightness);
        return new HslColor(1.0, hsl.H, hsl.S, targetL).ToRgb();
    }
}