using System;
using System.Collections.Generic;
using System.Globalization;

namespace Contellation.Icons
{
    /// <summary>
    /// Danh mục tên biểu tượng: tra mã ký tự theo tên và ngược lại, duyệt tất cả biểu tượng của một bộ.
    /// Tên không phân biệt hoa thường và bỏ qua dấu gạch (<c>arrow-left</c> = <c>ArrowLeft</c>).
    /// </summary>
    public static class IconCatalog
    {
        private sealed class SetData
        {
            public Dictionary<string, int> Exact = new Dictionary<string, int>(StringComparer.Ordinal);
            public Dictionary<string, int> Loose = new Dictionary<string, int>(StringComparer.Ordinal);
            public Dictionary<int, string> Reverse = new Dictionary<int, string>();
            public string[] Names = Array.Empty<string>();
        }

        private static readonly object _lock = new object();
        private static readonly SetData?[] _cache = new SetData?[6];

        // Thứ tự dò khi chuỗi không có tiền tố (ví dụ "Home24").
        private static readonly IconSet[] _bareOrder =
        {
            IconSet.FontAwesomeSolid, IconSet.MaterialDesign, IconSet.FluentRegular, IconSet.FluentFilled,
        };

        private static Type EnumTypeOf(IconSet set)
        {
            switch (set)
            {
                case IconSet.FontAwesomeSolid:
                case IconSet.FontAwesomeRegular:
                case IconSet.FontAwesomeBrands:
                    return typeof(FontAwesomeIcon);
                case IconSet.MaterialDesign:
                    return typeof(MaterialDesignIcon);
                case IconSet.FluentRegular:
                    return typeof(FluentRegularIcon);
                case IconSet.FluentFilled:
                    return typeof(FluentFilledIcon);
                default:
                    throw new ArgumentOutOfRangeException(nameof(set));
            }
        }

        private static int DataIndex(IconSet set)
        {
            // Ba bộ Font Awesome dùng chung một enum nên dùng chung dữ liệu tên.
            switch (set)
            {
                case IconSet.FontAwesomeRegular:
                case IconSet.FontAwesomeBrands:
                    return (int)IconSet.FontAwesomeSolid;
                default:
                    return (int)set;
            }
        }

        private static SetData Load(IconSet set)
        {
            var index = DataIndex(set);
            var data = _cache[index];
            if (data != null)
            {
                return data;
            }

            lock (_lock)
            {
                data = _cache[index];
                if (data != null)
                {
                    return data;
                }

                var type = EnumTypeOf((IconSet)index);
                var names = Enum.GetNames(type);
                var values = Enum.GetValues(type);
                data = new SetData();
                var list = new List<string>(names.Length);
                for (var i = 0; i < names.Length; i++)
                {
                    var name = names[i];
                    var code = Convert.ToInt32(values.GetValue(i), CultureInfo.InvariantCulture);
                    if (code == 0)
                    {
                        continue; // None
                    }

                    list.Add(name);
                    data.Exact[name] = code;
                    var loose = Normalize(name);
                    if (!data.Loose.ContainsKey(loose))
                    {
                        data.Loose[loose] = code;
                    }

                    if (!data.Reverse.ContainsKey(code))
                    {
                        data.Reverse[code] = name;
                    }
                }

                list.Sort(StringComparer.Ordinal);
                data.Names = list.ToArray();
                _cache[index] = data;
                return data;
            }
        }

        private static string Normalize(string name)
        {
            var chars = new char[name.Length];
            var n = 0;
            foreach (var ch in name)
            {
                if (ch == '-' || ch == '_' || ch == ' ' || ch == '.')
                {
                    continue;
                }

                chars[n++] = char.ToLowerInvariant(ch);
            }

            return new string(chars, 0, n);
        }

        /// <summary>Tất cả tên biểu tượng của một bộ (đã sắp xếp) - dùng cho trình chọn biểu tượng.</summary>
        public static IReadOnlyList<string> GetNames(IconSet set) => Load(set).Names;

        /// <summary>Tìm biểu tượng theo tên trong một bộ cụ thể.</summary>
        public static bool TryGet(IconSet set, string name, out IconGlyph glyph)
        {
            glyph = default;
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            var data = Load(set);
            name = name.Trim();
            if (!data.Exact.TryGetValue(name, out var code) && !data.Loose.TryGetValue(Normalize(name), out code))
            {
                return false;
            }

            glyph = new IconGlyph(ResolveSet(set, code), code);
            return true;
        }

        /// <summary>Tìm biểu tượng theo tên trong mọi bộ (dò theo thứ tự Font Awesome, Material, Fluent Regular, Fluent Filled).</summary>
        public static bool TryGet(string name, out IconGlyph glyph)
        {
            foreach (var set in _bareOrder)
            {
                if (TryGet(set, name, out glyph))
                {
                    return true;
                }
            }

            glyph = default;
            return false;
        }

        /// <summary>Tên biểu tượng theo mã ký tự, hoặc <c>null</c> nếu không có.</summary>
        public static string? GetName(IconGlyph glyph)
        {
            if (glyph.IsEmpty)
            {
                return null;
            }

            return Load(glyph.Set).Reverse.TryGetValue(glyph.CodePoint, out var name) ? name : null;
        }

        /// <summary>
        /// Chọn bộ Font Awesome phù hợp nhất cho một mã: logo thương hiệu -> Brands; Regular không có -> Solid.
        /// Với các bộ khác trả về đúng bộ đã cho.
        /// </summary>
        public static IconSet ResolveSet(IconSet requested, int codePoint)
        {
            switch (requested)
            {
                case IconSet.FontAwesomeSolid:
                case IconSet.FontAwesomeBrands:
                case IconSet.FontAwesomeRegular:
                    if (Array.BinarySearch(FontAwesomeData.BrandCodes, codePoint) >= 0)
                    {
                        return IconSet.FontAwesomeBrands;
                    }

                    if (requested == IconSet.FontAwesomeRegular && Array.BinarySearch(FontAwesomeData.RegularCodes, codePoint) >= 0)
                    {
                        return IconSet.FontAwesomeRegular;
                    }

                    return IconSet.FontAwesomeSolid;
                default:
                    return requested;
            }
        }

        internal static IEnumerable<IconSet> BareOrder => _bareOrder;
    }
}
