// Thêm mới: Loại bỏ thuộc tính khỏi danh sách cột tự sinh truy vấn SQL (ví dụ thuộc tính tính toán chỉ dùng ở UI/BLL).
namespace Contellation.General.Interfaces.Server
{
    /// <summary>
    /// Bỏ qua thuộc tính này khi bộ sinh truy vấn tạo SELECT/INSERT/UPDATE.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
    public sealed class SqlIgnoreAttribute : Attribute
    {
    }
}
