namespace Contellation.Custom.Enums.Control
{
    /// <summary>
    /// Chủ đề (theme) hiển thị của ứng dụng dùng thư viện Contellation.
    /// Dùng chung cho WPF và MAUI (ThemeManager của từng nền tảng).
    /// </summary>
    public enum ApplicationTheme
    {
        /// <summary>
        /// Chưa xác định chủ đề.
        /// </summary>
        Unknown,

        /// <summary>
        /// Chủ đề tối.
        /// </summary>
        Dark,

        /// <summary>
        /// Chủ đề sáng.
        /// </summary>
        Light,

        /// <summary>
        /// Chủ đề tương phản cao (chưa có bộ màu riêng; ThemeManager hiện coi như <see cref="Dark"/>).
        /// </summary>
        HighContrast
    }
}
