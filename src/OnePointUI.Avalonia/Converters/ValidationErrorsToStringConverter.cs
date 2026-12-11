using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Avalonia.Data.Converters;

namespace OnePointUI.Avalonia.Converters
{
    /// <summary>
    ///     把数据校验错误集合整理为去重后的错误消息集合。
    /// </summary>
    public sealed class ValidationErrorsToStringConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is not IEnumerable<object> errors) return value;

            var messages = new HashSet<string>();
            foreach (var error in errors)
            {
                switch (error)
                {
                    case string text when !string.IsNullOrEmpty(text):
                        messages.Add(text);
                        break;
                    case AggregateException agg:
                        foreach (var inner in agg.InnerExceptions)
                            messages.Add(inner.Message);
                        break;
                    case Exception ex:
                        messages.Add(ex.Message);
                        break;
                    case ValidationResult result when !string.IsNullOrEmpty(result.ErrorMessage):
                        messages.Add(result.ErrorMessage);
                        break;
                }
            }

            return messages;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
