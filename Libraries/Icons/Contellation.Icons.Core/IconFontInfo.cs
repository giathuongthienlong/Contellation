using System;
using System.Collections.Generic;

namespace Contellation.Icons
{
    /// <summary>
    /// Thông tin file font của từng <see cref="IconSet"/>: tên họ font, tên file, bí danh (MAUI), giấy phép.
    /// </summary>
    public sealed class IconFontInfo
    {
        private static readonly IconFontInfo[] _all =
        {
            new IconFontInfo(IconSet.FontAwesomeSolid, "Font Awesome 6 Free Solid", "fa-solid-900.ttf", "ContellationFaSolid",
                "Font Awesome Free 6.5.1 - Solid", "fa", "Font: SIL OFL 1.1; biểu tượng: CC BY 4.0", new[] { "fa", "fas", "fa-solid", "fontawesome", "fontawesome-solid" }),
            new IconFontInfo(IconSet.FontAwesomeRegular, "Font Awesome 6 Free Regular", "fa-regular-400.ttf", "ContellationFaRegular",
                "Font Awesome Free 6.5.1 - Regular", "far", "Font: SIL OFL 1.1; biểu tượng: CC BY 4.0", new[] { "far", "fa-regular", "fontawesome-regular" }),
            new IconFontInfo(IconSet.FontAwesomeBrands, "Font Awesome 6 Brands Regular", "fa-brands-400.ttf", "ContellationFaBrands",
                "Font Awesome Free 6.5.1 - Brands", "fab", "Font: SIL OFL 1.1; biểu tượng: CC BY 4.0 (logo thuộc chủ sở hữu thương hiệu)", new[] { "fab", "fa-brands", "fontawesome-brands" }),
            new IconFontInfo(IconSet.MaterialDesign, "Material Design Icons", "materialdesignicons-webfont.ttf", "ContellationMdi",
                "Material Design Icons 7.4.47 (Pictogrammers)", "mdi", "Apache 2.0", new[] { "mdi", "material", "materialdesign" }),
            new IconFontInfo(IconSet.FluentRegular, "FluentSystemIcons-Regular", "FluentSystemIcons-Regular.ttf", "ContellationFluentRegular",
                "Fluent System Icons (Microsoft) - Regular", "fluent", "MIT", new[] { "fluent", "fluent-regular", "fluentregular" }),
            new IconFontInfo(IconSet.FluentFilled, "FluentSystemIcons-Filled", "FluentSystemIcons-Filled.ttf", "ContellationFluentFilled",
                "Fluent System Icons (Microsoft) - Filled", "fluent-filled", "MIT", new[] { "fluent-filled", "fluentfilled", "fluent-fill" }),
        };

        private IconFontInfo(IconSet set, string familyName, string fileName, string alias, string displayName, string prefix, string license, string[] prefixes)
        {
            Set = set;
            FamilyName = familyName;
            FileName = fileName;
            Alias = alias;
            DisplayName = displayName;
            Prefix = prefix;
            License = license;
            Prefixes = prefixes;
        }

        /// <summary>Danh sách tất cả bộ biểu tượng.</summary>
        public static IReadOnlyList<IconFontInfo> All => _all;

        /// <summary>Lấy thông tin font của một bộ biểu tượng.</summary>
        public static IconFontInfo For(IconSet set)
        {
            var index = (int)set;
            if (index < 0 || index >= _all.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(set));
            }

            return _all[index];
        }

        public IconSet Set { get; }

        /// <summary>Tên họ font (dùng trong FontFamily của WPF, ví dụ "Font Awesome 6 Free Solid").</summary>
        public string FamilyName { get; }

        /// <summary>Tên file .ttf (đặt trong thư mục Fonts).</summary>
        public string FileName { get; }

        /// <summary>Bí danh font đăng ký trong MAUI (<c>UseContellationIcons()</c>).</summary>
        public string Alias { get; }

        public string DisplayName { get; }

        /// <summary>Tiền tố ngắn dùng trong chuỗi, ví dụ "fa" trong "fa:Star".</summary>
        public string Prefix { get; }

        public string License { get; }

        /// <summary>Mọi tiền tố được chấp nhận khi phân tích chuỗi (không phân biệt hoa thường).</summary>
        public IReadOnlyList<string> Prefixes { get; }

        public override string ToString() => DisplayName;
    }
}
