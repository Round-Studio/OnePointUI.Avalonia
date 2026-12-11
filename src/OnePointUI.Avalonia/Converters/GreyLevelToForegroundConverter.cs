using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using OnePointUI.Avalonia.Styling.Colors;

namespace OnePointUI.Avalonia.Converters
{
    /// <summary>
    ///     根据底色的明暗，返回与之对比清晰的浅色或深色文字画笔。
    /// </summary>
    public sealed class GreyLevelToForegroundConverter : IValueConverter
    {
        /// <summary>
        ///     深色底上使用的浅色文字。
        /// </summary>
        public static readonly IBrush LightBrush = new ImmutableSolidColorBrush(Color.Parse("#fafafa"));

        /// <summary>
        ///     浅色底上使用的深色文字。
        /// </summary>
        public static readonly IBrush DarkBrush = new ImmutableSolidColorBrush(Color.Parse("#212121"));

        /// <summary>
        ///     浅色主题的画布底色。
        /// </summary>
        public static readonly Color LightBackdrop = Color.FromRgb(0xF3, 0xF3, 0xF3);

        /// <summary>
        ///     深色主题的画布底色。
        /// </summary>
        public static readonly Color DarkBackdrop = Color.FromRgb(0x20, 0x20, 0x20);

        /// <summary>
        ///     获取指定主题的画布底色。
        /// </summary>
        public static Color GetBackdropColor(ThemeVariant? theme)
        {
            return theme == ThemeVariant.Dark ? DarkBackdrop : LightBackdrop;
        }

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not IBrush colorBrush)
                return null;

            return Convert(colorBrush);
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }

        public static IBrush Convert(IBrush? inBrush)
        {
            var backdrop = GetBackdropColor(Application.Current?.ActualThemeVariant);
            return Convert(inBrush, backdrop);
        }

        public static IBrush Convert(IBrush? inBrush, Color backdrop)
        {
            if (inBrush is not ISolidColorBrush colorBrush)
                return LightBrush;

            var color = colorBrush.Color;
            if (colorBrush.Opacity < 1.0)
            {
                var effectiveAlpha = (byte)Math.Clamp(
                    Math.Round(color.A * Math.Clamp(colorBrush.Opacity, 0.0, 1.0)),
                    0,
                    255);
                color = Color.FromArgb(effectiveAlpha, color.R, color.G, color.B);
            }

            var greyLevel = color.GetGrayLevel(backdrop);

            return greyLevel < 0.5 ? LightBrush : DarkBrush;
        }
    }
}
