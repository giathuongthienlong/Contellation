namespace Contellation.Icons
{
    /// <summary>Phương thức mở rộng tiện dụng cho các enum biểu tượng.</summary>
    public static class IconGlyphExtensions
    {
        /// <summary>Font Awesome -&gt; <see cref="IconGlyph"/> với kiểu nét chỉ định (mặc định tự chọn).</summary>
        public static IconGlyph ToGlyph(this FontAwesomeIcon icon, FontAwesomeStyle style = FontAwesomeStyle.Auto)
            => IconGlyph.FromFontAwesome(icon, style);

        public static IconGlyph ToGlyph(this MaterialDesignIcon icon) => icon;

        public static IconGlyph ToGlyph(this FluentRegularIcon icon) => icon;

        public static IconGlyph ToGlyph(this FluentFilledIcon icon) => icon;

        /// <summary>Chuỗi ký tự của biểu tượng (để gán vào Text với FontFamily tương ứng).</summary>
        public static string ToText(this IconGlyph glyph) => glyph.Text;

        /// <summary>Fluent Regular -&gt; Filled cùng tên; không có bản Filled thì giữ nguyên bản Regular.</summary>
        public static IconGlyph ToFilled(this FluentRegularIcon icon)
            => IconCatalog.TryGet(IconSet.FluentFilled, icon.ToString(), out var filled) ? filled : (IconGlyph)icon;

        /// <summary>Fluent Filled -&gt; Regular cùng tên; không có bản Regular thì giữ nguyên bản Filled.</summary>
        public static IconGlyph ToRegular(this FluentFilledIcon icon)
            => IconCatalog.TryGet(IconSet.FluentRegular, icon.ToString(), out var regular) ? regular : (IconGlyph)icon;

        /// <summary>Đổi biểu tượng Fluent giữa Regular và Filled theo tên. Bộ khác giữ nguyên.</summary>
        public static IconGlyph WithFilled(this IconGlyph glyph, bool filled)
        {
            var target = filled ? IconSet.FluentFilled : IconSet.FluentRegular;
            if (glyph.IsEmpty || (glyph.Set != IconSet.FluentRegular && glyph.Set != IconSet.FluentFilled) || glyph.Set == target)
            {
                return glyph;
            }

            var name = glyph.Name;
            return name != null && IconCatalog.TryGet(target, name, out var swapped) ? swapped : glyph;
        }
    }
}
