using System;
using System.ComponentModel;

namespace Contellation.Icons
{
    /// <summary>
    /// Một biểu tượng cụ thể = (bộ biểu tượng, mã ký tự). Là kiểu chung cho mọi bộ font, dùng được ở WPF, MAUI, Blazor.
    /// <para>Tạo từ enum (<c>FontAwesomeIcon.Star</c>), từ chuỗi (<c>"fa:Star"</c>, <c>"mdi:account"</c>,
    /// <c>"fluent:Home24"</c>) hoặc dùng <see cref="Parse(string)"/>.</para>
    /// </summary>
    [TypeConverter(typeof(IconGlyphConverter))]
    public readonly struct IconGlyph : IEquatable<IconGlyph>
    {
        public IconGlyph(IconSet set, int codePoint)
        {
            Set = set;
            CodePoint = codePoint;
        }

        /// <summary>Biểu tượng rỗng (không vẽ gì).</summary>
        public static IconGlyph Empty => default;

        public IconSet Set { get; }

        /// <summary>Mã Unicode của ký tự trong font (có thể &gt; 0xFFFF).</summary>
        public int CodePoint { get; }

        public bool IsEmpty => CodePoint == 0;

        /// <summary>Chuỗi ký tự cần vẽ bằng font của <see cref="Set"/>.</summary>
        public string Text => IsEmpty ? string.Empty : char.ConvertFromUtf32(CodePoint);

        /// <summary>Thông tin font của biểu tượng.</summary>
        public IconFontInfo Font => IconFontInfo.For(Set);

        /// <summary>Tên biểu tượng (nếu tra được), ví dụ "Star".</summary>
        public string? Name => IconCatalog.GetName(this);

        // ---- Phân tích chuỗi ----

        /// <summary>Phân tích chuỗi dạng "tiền_tố:Tên" (ví dụ "fa:Star", "mdi:account-circle", "fluent:Home24").</summary>
        /// <exception cref="FormatException">Không tìm thấy biểu tượng.</exception>
        public static IconGlyph Parse(string text)
        {
            if (TryParse(text, out var glyph))
            {
                return glyph;
            }

            throw new FormatException(
                $"Không tìm thấy biểu tượng '{text}'. Dùng dạng 'tiền_tố:Tên', ví dụ 'fa:Star', 'far:Heart', 'fab:Github', 'mdi:Account', 'fluent:Home24', 'fluent-filled:Home24'.");
        }

        /// <summary>Phân tích chuỗi, trả về <c>false</c> nếu không tìm thấy. Chuỗi rỗng cho <see cref="Empty"/>.</summary>
        public static bool TryParse(string? text, out IconGlyph glyph)
        {
            glyph = default;
            if (text == null)
            {
                return false;
            }

            text = text.Trim();
            if (text.Length == 0)
            {
                return true;
            }

            // "prefix:Name" hoặc "prefix.Name"
            foreach (var separator in new[] { ':', '.', '/' })
            {
                var index = text.IndexOf(separator);
                if (index <= 0 || index == text.Length - 1)
                {
                    continue;
                }

                if (TryGetSet(text.Substring(0, index), out var set))
                {
                    return IconCatalog.TryGet(set, text.Substring(index + 1), out glyph);
                }
            }

            // Không có tiền tố: tìm trong mọi bộ.
            return IconCatalog.TryGet(text, out glyph);
        }

        /// <summary>Đổi tiền tố ("fa", "mdi", "fluent-filled"...) sang <see cref="IconSet"/>.</summary>
        public static bool TryGetSet(string prefix, out IconSet set)
        {
            prefix = prefix.Trim();
            foreach (var info in IconFontInfo.All)
            {
                foreach (var p in info.Prefixes)
                {
                    if (string.Equals(p, prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        set = info.Set;
                        return true;
                    }
                }
            }

            set = default;
            return false;
        }

        // ---- Chuyển đổi ngầm từ enum ----

        public static implicit operator IconGlyph(FontAwesomeIcon icon) => FromFontAwesome(icon, FontAwesomeStyle.Auto);

        public static implicit operator IconGlyph(MaterialDesignIcon icon) => new IconGlyph(IconSet.MaterialDesign, (int)icon);

        public static implicit operator IconGlyph(FluentRegularIcon icon) => new IconGlyph(IconSet.FluentRegular, (int)icon);

        public static implicit operator IconGlyph(FluentFilledIcon icon) => new IconGlyph(IconSet.FluentFilled, (int)icon);

        /// <summary>Tạo biểu tượng Font Awesome với kiểu nét chỉ định.</summary>
        public static IconGlyph FromFontAwesome(FontAwesomeIcon icon, FontAwesomeStyle style = FontAwesomeStyle.Auto)
        {
            var code = (int)icon;
            if (code == 0)
            {
                return default;
            }

            IconSet requested;
            switch (style)
            {
                case FontAwesomeStyle.Regular:
                    requested = IconSet.FontAwesomeRegular;
                    break;
                case FontAwesomeStyle.Brands:
                    requested = IconSet.FontAwesomeBrands;
                    break;
                default:
                    requested = IconSet.FontAwesomeSolid;
                    break;
            }

            return new IconGlyph(IconCatalog.ResolveSet(requested, code), code);
        }

        // ---- So sánh ----

        public bool Equals(IconGlyph other) => Set == other.Set && CodePoint == other.CodePoint;

        public override bool Equals(object? obj) => obj is IconGlyph other && Equals(other);

        public override int GetHashCode() => ((int)Set * 397) ^ CodePoint;

        public static bool operator ==(IconGlyph left, IconGlyph right) => left.Equals(right);

        public static bool operator !=(IconGlyph left, IconGlyph right) => !left.Equals(right);

        /// <summary>Dạng chuỗi có thể phân tích lại, ví dụ "fa:Star".</summary>
        public override string ToString()
        {
            if (IsEmpty)
            {
                return string.Empty;
            }

            var name = Name;
            return name == null
                ? Font.Prefix + ":U+" + CodePoint.ToString("X")
                : Font.Prefix + ":" + name;
        }
    }
}
