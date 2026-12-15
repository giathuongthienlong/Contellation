namespace Contellation.Custom.Enums.Control
{
    /// <summary>
    /// Thêm (TitleBar/Window): hành vi khi người dùng bấm nút Đóng (hoặc Alt+F4 / Window.Close()) trên ui:Window.
    /// Các thao tác "thoát thật" (Window.ExitApplication(), Window.ForceClose(), Application.Shutdown, menu Exit của khay)
    /// luôn đóng cửa sổ, không theo giá trị này.
    /// </summary>
    public enum WindowCloseBehavior
    {
        /// <summary>Đóng hẳn cửa sổ (mặc định, như WPF). Kết hợp Window.ShutdownOnClose để tắt luôn ứng dụng.</summary>
        Close,

        /// <summary>Không đóng, chỉ thu nhỏ xuống thanh tác vụ (nếu MinimizeToTray = true thì vào khay).</summary>
        Minimize,

        /// <summary>Không đóng, ẩn cửa sổ và hiện biểu tượng ở khay hệ thống (TrayIcon).</summary>
        HideToTray
    }
}
