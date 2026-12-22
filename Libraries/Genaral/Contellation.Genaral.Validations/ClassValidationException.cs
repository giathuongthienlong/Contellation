// Thêm mới: Ngoại lệ chuyên biệt khi gọi ValidationSummary.ThrowIfInvalid() để tầng gọi xử lý lỗi đầu vào thống nhất.
namespace Contellation.Genaral.Validations
{
    /// <summary>
    /// Ngoại lệ được ném khi đối tượng không thỏa mãn một hoặc nhiều quy tắc kiểm tra dữ liệu.
    /// </summary>
    public sealed class ClassValidationException : Exception
    {
        /// <summary>Bản tổng hợp kết quả kiểm tra chứa toàn bộ danh sách lỗi.</summary>
        public ValidationSummary Summary { get; }

        /// <summary>Danh sách các lỗi kiểm tra dữ liệu.</summary>
        public IReadOnlyList<FieldValidationError> Errors => Summary.Errors;

        /// <summary>Khởi tạo ngoại lệ từ kết quả kiểm tra <paramref name="summary"/>.</summary>
        public ClassValidationException(ValidationSummary summary)
            : base(summary?.ToMessageString() ?? "Dữ liệu không hợp lệ.")
        {
            Summary = summary ?? throw new ArgumentNullException(nameof(summary));
        }
    }
}
