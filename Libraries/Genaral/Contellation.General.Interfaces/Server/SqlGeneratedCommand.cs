// Thêm mới: Kết quả sinh truy vấn gồm câu lệnh SQL đã tham số hóa và từ điển tham số đi kèm.
namespace Contellation.General.Interfaces.Server
{
    /// <summary>
    /// Chứa câu lệnh SQL Server đã được sinh tự động cùng danh sách tham số an toàn chống SQL Injection.
    /// </summary>
    public sealed class SqlGeneratedCommand
    {
        /// <summary>Câu lệnh T-SQL đã tham số hóa 100%.</summary>
        public string Sql { get; }

        /// <summary>Từ điển tham số truyền vào <see cref="In_SqlExecute"/>.</summary>
        public Dictionary<string, object?> Parameters { get; }

        public SqlGeneratedCommand(string sql, Dictionary<string, object?> parameters)
        {
            Sql = sql;
            Parameters = parameters;
        }
    }
}
