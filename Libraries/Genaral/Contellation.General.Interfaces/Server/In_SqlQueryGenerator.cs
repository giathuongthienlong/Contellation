// Thêm mới: Interface trừu tượng hóa bộ sinh truy vấn T-SQL tự động từ metadata của lớp hoặc interface thực thể.
namespace Contellation.General.Interfaces.Server
{
    /// <summary>
    /// Sinh câu lệnh T-SQL tham số hóa (SELECT, COUNT, INSERT, UPDATE, DELETE, EXEC SP) từ lớp hoặc interface.
    /// Tự động chèn bộ lọc đa công ty (CompanyId) và xóa mềm (IsDeleted) khi thực thể hỗ trợ.
    /// </summary>
    public interface In_SqlQueryGenerator
    {
        /// <summary>Sinh câu lệnh SELECT có hỗ trợ lọc, tìm kiếm, sắp xếp, phân trang và phạm vi đa công ty.</summary>
        SqlGeneratedCommand BuildSelect(Type entityType, SqlQueryFilter? filter = null);

        /// <summary>Sinh câu lệnh SELECT theo khóa chính kèm kiểm tra phạm vi đa công ty.</summary>
        SqlGeneratedCommand BuildSelectById(Type entityType, object id, IReadOnlyCollection<string>? allowedCompanyIds = null, bool useView = false);

        /// <summary>Sinh câu lệnh SELECT COUNT(1) với cùng bộ lọc (phục vụ phân trang).</summary>
        SqlGeneratedCommand BuildCount(Type entityType, SqlQueryFilter? filter = null);

        /// <summary>Sinh câu lệnh INSERT từ giá trị các thuộc tính ghi được của thực thể.</summary>
        SqlGeneratedCommand BuildInsert(Type entityType, object entity, bool returnIdentity = false);

        /// <summary>Sinh câu lệnh UPDATE theo khóa chính kèm phạm vi đa công ty.</summary>
        SqlGeneratedCommand BuildUpdate(Type entityType, object entity, IReadOnlyCollection<string>? allowedCompanyIds = null);

        /// <summary>Sinh câu lệnh xóa mềm (UPDATE IsDeleted = 1) nếu thực thể có cột xóa mềm.</summary>
        SqlGeneratedCommand BuildSoftDelete(Type entityType, object id, string? updatedBy = null, IReadOnlyCollection<string>? allowedCompanyIds = null);

        /// <summary>Sinh câu lệnh DELETE vật lý theo khóa chính kèm phạm vi đa công ty.</summary>
        SqlGeneratedCommand BuildHardDelete(Type entityType, object id, IReadOnlyCollection<string>? allowedCompanyIds = null);

        /// <summary>Sinh câu lệnh EXEC Stored Procedure tham số hóa từ tên thủ tục và đối tượng tham số.</summary>
        SqlGeneratedCommand BuildStoredProcedure(string procedureName, object? parameters = null, string schema = "dbo");
    }
}
