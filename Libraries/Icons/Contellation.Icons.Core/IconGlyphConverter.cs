using System;
using System.ComponentModel;
using System.Globalization;

namespace Contellation.Icons
{
    /// <summary>
    /// TypeConverter cho XAML / binding: chuỗi ("fa:Star") hoặc enum biểu tượng -&gt; <see cref="IconGlyph"/>.
    /// </summary>
    public sealed class IconGlyphConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
            => sourceType == typeof(string)
               || sourceType == typeof(FontAwesomeIcon)
               || sourceType == typeof(MaterialDesignIcon)
               || sourceType == typeof(FluentRegularIcon)
               || sourceType == typeof(FluentFilledIcon)
               || base.CanConvertFrom(context, sourceType);

        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            switch (value)
            {
                case string text:
                    return IconGlyph.Parse(text);
                case FontAwesomeIcon fa:
                    return (IconGlyph)fa;
                case MaterialDesignIcon md:
                    return (IconGlyph)md;
                case FluentRegularIcon fr:
                    return (IconGlyph)fr;
                case FluentFilledIcon ff:
                    return (IconGlyph)ff;
                default:
                    return base.ConvertFrom(context, culture, value);
            }
        }

        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
            => destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        {
            if (destinationType == typeof(string) && value is IconGlyph glyph)
            {
                return glyph.ToString();
            }

            return base.ConvertTo(context, culture, value, destinationType);
        }
    }
}
