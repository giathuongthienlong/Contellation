namespace Contellation.Custom.Enums.Control
{
    /// <summary>
    /// Kiểu màu (appearance) của control, ví dụ Button.Appearance trên WPF và MAUI.
    /// </summary>
    public enum ControlAppearance
    {
        /// <summary>
        /// Màu theo màu nhấn (accent) của theme hiện tại.
        /// </summary>
        Primary,

        /// <summary>
        /// Màu theo màu control mặc định của theme hiện tại.
        /// </summary>
        Secondary,

        /// <summary>
        /// Màu thông tin (xanh dương).
        /// </summary>
        Info,

        /// <summary>
        /// Màu tối.
        /// </summary>
        Dark,

        /// <summary>
        /// Màu sáng.
        /// </summary>
        Light,

        /// <summary>
        /// Màu nguy hiểm (đỏ).
        /// </summary>
        Danger,

        /// <summary>
        /// Màu thành công (xanh lá).
        /// </summary>
        Success,

        /// <summary>
        /// Màu cảnh báo (cam).
        /// </summary>
        Caution,

        /// <summary>
        /// Trong suốt.
        /// </summary>
        Transparent
    }
}
