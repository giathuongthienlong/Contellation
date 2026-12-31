// Thêm mới: Thực thể lưu tùy chọn giao diện và ghi nhớ tên đăng nhập (không lưu mật khẩu hay token ra đĩa).
namespace Systems.ViewModels.Models
{
    /// <summary>
    /// Tùy chọn không nhạy cảm lưu cục bộ cho tính năng Ghi nhớ đăng nhập và giao diện Sáng/Tối.
    /// </summary>
    public sealed class En_LoginPreference
    {
        public bool RememberMe { get; set; } = true;
        public string UsernameOrEmail { get; set; } = string.Empty;
        public string PreferredCompanyId { get; set; } = "CMP_A";
        // Xóa: Bỏ trường lưu phân hệ đăng nhập vì không còn được sử dụng; tệp cũ vẫn đọc được do JSON bỏ qua trường không xác định.
        public bool IsDarkTheme { get; set; }
    }
}
