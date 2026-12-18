namespace Contellation.Icons
{
    /// <summary>
    /// Bộ biểu tượng (mỗi bộ ứng với một file font). Giá trị mặc định (0) là Font Awesome Solid.
    /// </summary>
    public enum IconSet
    {
        /// <summary>Font Awesome 6 Free - Solid (fa-solid-900.ttf).</summary>
        FontAwesomeSolid = 0,

        /// <summary>Font Awesome 6 Free - Regular (fa-regular-400.ttf). Chỉ có ~210 biểu tượng.</summary>
        FontAwesomeRegular = 1,

        /// <summary>Font Awesome 6 Brands (fa-brands-400.ttf): logo thương hiệu (GitHub, Facebook...).</summary>
        FontAwesomeBrands = 2,

        /// <summary>Material Design Icons của Pictogrammers (materialdesignicons-webfont.ttf).</summary>
        MaterialDesign = 3,

        /// <summary>Fluent System Icons (Microsoft) - nét viền (FluentSystemIcons-Regular.ttf).</summary>
        FluentRegular = 4,

        /// <summary>Fluent System Icons (Microsoft) - tô đặc (FluentSystemIcons-Filled.ttf).</summary>
        FluentFilled = 5,
    }

    /// <summary>Kiểu nét của Font Awesome khi đổi <see cref="FontAwesomeIcon"/> sang <see cref="IconGlyph"/>.</summary>
    public enum FontAwesomeStyle
    {
        /// <summary>Tự chọn: logo thương hiệu dùng Brands, còn lại dùng Solid.</summary>
        Auto = 0,

        /// <summary>Nét đặc (đầy đủ nhất).</summary>
        Solid = 1,

        /// <summary>Nét viền. Biểu tượng không có bản Regular sẽ tự dùng Solid.</summary>
        Regular = 2,

        /// <summary>Logo thương hiệu.</summary>
        Brands = 3,
    }
}
