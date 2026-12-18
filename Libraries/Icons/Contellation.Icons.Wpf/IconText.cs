using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace Contellation.Icons
{
    /// <summary>
    /// Chèn biểu tượng vào giữa văn bản của TextBlock bằng cú pháp <c>:tên:</c>.
    /// <code>
    /// &lt;TextBlock icons:IconText.Text="Lưu :fa.Floppy-Disk: hoặc :mdi.Close: huỷ"/&gt;
    /// </code>
    /// Tên viết như <see cref="IconGlyph.Parse(string)"/> nhưng dùng dấu chấm thay dấu hai chấm cho tiền tố
    /// (<c>:fa.Star:</c>, <c>:fluent.Home24:</c>); không có tiền tố thì tìm trong mọi bộ. Đoạn không phải biểu tượng
    /// (ví dụ giờ "12:30:45") được giữ nguyên.
    /// </summary>
    public static class IconText
    {
        private static readonly Regex Pattern = new(@":([A-Za-z0-9_\-\.]+):", RegexOptions.Compiled);

        public static readonly DependencyProperty TextProperty = DependencyProperty.RegisterAttached(
            "Text", typeof(string), typeof(IconText), new PropertyMetadata(null, OnTextChanged));

        public static string? GetText(DependencyObject element) => (string?)element.GetValue(TextProperty);

        public static void SetText(DependencyObject element, string? value) => element.SetValue(TextProperty, value);

        private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not TextBlock block)
            {
                return;
            }

            block.Inlines.Clear();
            var text = e.NewValue as string;
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            var position = 0;
            foreach (Match match in Pattern.Matches(text))
            {
                if (!IconGlyph.TryParse(match.Groups[1].Value, out var glyph) || glyph.IsEmpty)
                {
                    continue; // không phải biểu tượng: để lại trong đoạn chữ thường
                }

                if (match.Index > position)
                {
                    block.Inlines.Add(new Run(text.Substring(position, match.Index - position)));
                }

                block.Inlines.Add(new Run(glyph.Text) { FontFamily = IconFonts.GetFontFamily(glyph.Set) });
                position = match.Index + match.Length;
            }

            if (position < text.Length)
            {
                block.Inlines.Add(new Run(text.Substring(position)));
            }
        }
    }
}
