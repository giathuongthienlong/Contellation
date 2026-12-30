// Thêm mới: Lưu phạm vi công ty theo luồng thực thi bất đồng bộ (AsyncLocal) để tầng DAL/bộ sinh SQL đọc được mà không phải đổi chữ ký mọi hàm cũ.
namespace Contellation.General.Interfaces.Server
{
    /// <summary>
    /// Truy cập phạm vi công ty của request hiện tại. Null nghĩa là không chạy trong request API (ví dụ công cụ nội bộ), giữ hành vi cũ.
    /// </summary>
    public static class SqlTenantScopeAccessor
    {
        private static readonly AsyncLocal<SqlTenantScope?> _current = new();

        /// <summary>Phạm vi công ty của request hiện tại.</summary>
        public static SqlTenantScope? Current
        {
            get => _current.Value;
            set => _current.Value = value;
        }
    }
}
