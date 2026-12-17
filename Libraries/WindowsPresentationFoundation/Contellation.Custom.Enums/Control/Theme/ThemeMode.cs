namespace Contellation.Custom.Enums.Control
{
    /// <summary>
    /// Chế độ chủ đề của <c>Contellation.Custom.Themes.ThemeManager</c> (WPF).
    /// </summary>
    /// <remarks>
    /// Thêm (pt56u): tách khỏi <see cref="ApplicationTheme"/> vì <see cref="ApplicationTheme"/> nằm trong Core dùng chung với MAUI
    /// và mô tả chủ đề <b>đang hiển thị</b>; còn "theo Windows" là một <b>chế độ</b> (chủ đề hiển thị thay đổi theo hệ thống),
    /// nên thêm giá trị vào enum dùng chung sẽ làm MAUI phải xử lý một giá trị không có nghĩa với nó.
    /// </remarks>
    public enum ThemeMode
    {
        /// <summary>Luôn dùng chủ đề sáng.</summary>
        Light,

        /// <summary>Luôn dùng chủ đề tối.</summary>
        Dark,

        /// <summary>Luôn dùng chủ đề tương phản cao (màu lấy từ bảng tương phản cao của Windows).</summary>
        HighContrast,

        /// <summary>
        /// Theo Windows: bật tương phản cao của Windows → HighContrast; ngược lại theo cài đặt
        /// "Choose your default app mode" (Light/Dark). Tự cập nhật khi người dùng đổi cài đặt Windows.
        /// </summary>
        FollowWindows
    }
}
