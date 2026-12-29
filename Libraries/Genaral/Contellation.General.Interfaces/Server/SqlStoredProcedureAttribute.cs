// Thêm mới: Khai báo tên Stored Procedure SQL Server trên lớp tham số để gọi thủ tục lưu trữ tự động.
namespace Contellation.General.Interfaces.Server
{
    /// <summary>
    /// Gắn lên lớp tham số đại diện cho một Stored Procedure trong SQL Server.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface, Inherited = true, AllowMultiple = false)]
    public sealed class SqlStoredProcedureAttribute : Attribute
    {
        /// <summary>Tên Stored Procedure trong SQL Server.</summary>
        public string Name { get; }

        /// <summary>Tên schema (mặc định là <c>dbo</c>).</summary>
        public string Schema { get; set; } = "dbo";

        public SqlStoredProcedureAttribute(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Tên Stored Procedure không được để trống.", nameof(name));
            Name = name.Trim();
        }
    }
}
