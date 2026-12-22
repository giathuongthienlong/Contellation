// Thêm mới: Thông tin chi tiết một lỗi hoặc thông báo trả về từ SQL Server (token ERROR 0xAA / INFO 0xAB).
namespace Contellation.Genaral.Servers.Tds
{
    /// <summary>
    /// Đại diện cho một bản ghi lỗi hoặc thông báo từ SQL Server.
    /// </summary>
    public sealed class SqlServerError
    {
        /// <summary>Mã lỗi SQL Server (ví dụ 2627: trùng khóa, 18456: sai mật khẩu).</summary>
        public int Number { get; }

        /// <summary>Trạng thái nội bộ của lỗi.</summary>
        public byte State { get; }

        /// <summary>Mức độ nghiêm trọng (Severity/Class). Giá trị &gt;= 11 là lỗi thực thi.</summary>
        public byte Severity { get; }

        /// <summary>Nội dung thông báo lỗi từ SQL Server.</summary>
        public string Message { get; }

        /// <summary>Tên máy chủ SQL Server phát sinh lỗi.</summary>
        public string Server { get; }

        /// <summary>Tên stored procedure (nếu có).</summary>
        public string Procedure { get; }

        /// <summary>Số dòng trong câu lệnh SQL phát sinh lỗi.</summary>
        public int LineNumber { get; }

        /// <summary>
        /// Khởi tạo đối tượng lỗi SQL Server từ dữ liệu gói TDS.
        /// </summary>
        public SqlServerError(int number, byte state, byte severity, string message, string server, string procedure, int lineNumber)
        {
            Number = number;
            State = state;
            Severity = severity;
            Message = message;
            Server = server;
            Procedure = procedure;
            LineNumber = lineNumber;
        }

        /// <inheritdoc />
        public override string ToString()
        {
            string proc = string.IsNullOrEmpty(Procedure) ? string.Empty : $" (Proc: {Procedure})";
            return $"SQL Error {Number} (Severity {Severity}, State {State}, Line {LineNumber}){proc}: {Message}";
        }
    }
}
