// Thêm mới: Ngoại lệ có kiểu rõ ràng cho lỗi SQL Server, kế thừa DbException chuẩn của .NET BCL.
using System.Data.Common;

namespace Contellation.Genaral.Servers.Tds
{
    /// <summary>
    /// Ngoại lệ được ném ra khi SQL Server trả về lỗi hoặc giao thức TDS gặp sự cố.
    /// </summary>
    public sealed class SqlServerException : DbException
    {
        // Thêm mới: Tập mã lỗi tạm thời phổ biến của SQL Server/Azure SQL để nơi gọi có thể quyết định retry an toàn.
        private static readonly HashSet<int> _transientErrorNumbers = new()
        {
            -2, 20, 64, 233, 4060, 10053, 10054, 10060, 10928, 10929, 40197, 40501, 40613, 49918, 49919, 49920
        };

        /// <summary>Danh sách đầy đủ các lỗi mà SQL Server trả về trong gói phản hồi.</summary>
        public IReadOnlyList<SqlServerError> Errors { get; }

        /// <summary>Mã lỗi chính (của lỗi đầu tiên, hoặc -1 nếu lỗi giao thức phía client).</summary>
        public int Number => Errors.Count > 0 ? Errors[0].Number : -1;

        /// <summary>Mức độ nghiêm trọng của lỗi đầu tiên.</summary>
        public byte Severity => Errors.Count > 0 ? Errors[0].Severity : (byte)0;

        /// <summary>Trạng thái của lỗi đầu tiên.</summary>
        public byte State => Errors.Count > 0 ? Errors[0].State : (byte)0;

        /// <summary>Số dòng SQL gây lỗi.</summary>
        public int LineNumber => Errors.Count > 0 ? Errors[0].LineNumber : 0;

        /// <summary>Cho biết lỗi có phải lỗi tạm thời (có thể thử lại) hay không.</summary>
        public override bool IsTransient => Errors.Any(e => _transientErrorNumbers.Contains(e.Number));

        /// <summary>
        /// Khởi tạo ngoại lệ từ danh sách lỗi SQL Server trả về.
        /// </summary>
        public SqlServerException(IReadOnlyList<SqlServerError> errors)
            : base(errors.Count > 0 ? string.Join(Environment.NewLine, errors.Select(e => e.Message)) : "SQL Server trả về lỗi không xác định.")
        {
            Errors = errors;
        }

        /// <summary>
        /// Khởi tạo ngoại lệ giao thức hoặc bảo mật phía client.
        /// </summary>
        public SqlServerException(string message, Exception? innerException = null)
            : base(message, innerException)
        {
            Errors = Array.Empty<SqlServerError>();
        }
    }
}
