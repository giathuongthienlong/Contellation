// Thêm mới: Đánh dấu thuộc tính khóa chính để bộ sinh truy vấn tự tạo điều kiện WHERE cho SelectById/Update/Delete.
namespace Contellation.General.Interfaces.Server
{
    /// <summary>
    /// Đánh dấu thuộc tính là khóa chính (Primary Key) của bảng SQL Server.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
    public sealed class SqlKeyAttribute : Attribute
    {
    }
}
