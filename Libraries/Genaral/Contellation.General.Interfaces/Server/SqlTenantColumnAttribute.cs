// Thêm mới: Đánh dấu cột định danh công ty (Multi-Company) để bộ sinh truy vấn tự động chèn điều kiện lọc dữ liệu theo công ty được phép truy cập.
namespace Contellation.General.Interfaces.Server
{
    /// <summary>
    /// Đánh dấu thuộc tính phân tách dữ liệu đa công ty (mặc định là <c>CompanyId</c>).
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
    public sealed class SqlTenantColumnAttribute : Attribute
    {
    }
}
