// Thêm mới: Liệt kê hồ sơ nền tảng ứng dụng để phân luồng Shared Project theo thiết bị (Desktop/Mobile/Web...).
namespace Contellation.Genaral.Modules
{
    /// <summary>
    /// Hồ sơ nền tảng ứng dụng dùng để mở/đóng các Shared Project Contellation.Genaral phù hợp.
    /// </summary>
    public enum AppPlatform
    {
        /// <summary>Mở toàn bộ Shared Project (mặc định khi build chung).</summary>
        All,

        /// <summary>Ứng dụng máy tính (WPF/WinForms/Console desktop).</summary>
        Desktop,

        /// <summary>Ứng dụng di động (MAUI/Xamarin) — ưu tiên gói nhẹ như Https, QRCoder, Validations.</summary>
        Mobile,

        /// <summary>Ứng dụng web (ASP.NET / Blazor).</summary>
        Web,

        /// <summary>Ứng dụng dòng lệnh.</summary>
        Console,

        /// <summary>Dịch vụ nền / Windows Service / Worker.</summary>
        Service,

        /// <summary>Tự chọn từng gói bằng cờ <c>UseContellationXxx</c> hoặc gọi API mở/đóng thủ công.</summary>
        Custom
    }
}
