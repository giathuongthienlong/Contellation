// Thêm mới: Đánh dấu cột xóa mềm (IsDeleted) để bộ sinh truy vấn tự lọc bản ghi chưa xóa và sinh câu lệnh UPDATE khi SoftDelete.
namespace Contellation.General.Interfaces.Server
{
    /// <summary>
    /// Đánh dấu cột xóa mềm (mặc định là <c>IsDeleted</c>).
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
    public sealed class SqlSoftDeleteColumnAttribute : Attribute
    {
    }
}
