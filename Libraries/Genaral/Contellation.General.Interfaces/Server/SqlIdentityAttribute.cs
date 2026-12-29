// Thêm mới: Đánh dấu cột tự tăng (IDENTITY) để bỏ qua khi INSERT và lấy lại giá trị qua SCOPE_IDENTITY().
namespace Contellation.General.Interfaces.Server
{
    /// <summary>
    /// Đánh dấu cột tự tăng (IDENTITY) do SQL Server tự cấp phát khi INSERT.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
    public sealed class SqlIdentityAttribute : Attribute
    {
    }
}
