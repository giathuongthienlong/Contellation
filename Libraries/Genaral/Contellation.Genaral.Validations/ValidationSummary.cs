// Thêm mới: Kết quả tổng hợp sau khi kiểm tra một class, hỗ trợ lấy lỗi đầu tiên, lỗi theo tên trường, ghép chuỗi hoặc ném ngoại lệ.
namespace Contellation.Genaral.Validations
{
    /// <summary>
    /// Kết quả tổng hợp của quá trình kiểm tra dữ liệu bằng <see cref="ClassValidator"/>.
    /// </summary>
    public sealed class ValidationSummary
    {
        private readonly List<FieldValidationError> _errors;

        /// <summary>Khởi tạo kết quả kiểm tra từ danh sách lỗi (rỗng nghĩa là hợp lệ).</summary>
        public ValidationSummary(IEnumerable<FieldValidationError>? errors = null)
        {
            _errors = errors is null ? new List<FieldValidationError>() : new List<FieldValidationError>(errors);
        }

        /// <summary><c>true</c> nếu không có lỗi nào; ngược lại là <c>false</c>.</summary>
        public bool IsValid => _errors.Count == 0;

        /// <summary>Danh sách toàn bộ lỗi phát hiện được theo thứ tự thuộc tính.</summary>
        public IReadOnlyList<FieldValidationError> Errors => _errors;

        /// <summary>Lỗi đầu tiên (hoặc <c>null</c> nếu hợp lệ).</summary>
        public FieldValidationError? FirstError => _errors.Count > 0 ? _errors[0] : null;

        /// <summary>Nội dung thông báo của lỗi đầu tiên (hoặc <c>null</c> nếu hợp lệ).</summary>
        public string? FirstErrorMessage => FirstError?.ErrorMessage;

        /// <summary>Lấy toàn bộ lỗi thuộc về một thuộc tính hoặc đường dẫn thành viên cụ thể.</summary>
        public IReadOnlyList<FieldValidationError> GetErrors(string propertyName)
        {
            if (string.IsNullOrWhiteSpace(propertyName))
                return Array.Empty<FieldValidationError>();

            return _errors
                .Where(e => e.PropertyName.Equals(propertyName, StringComparison.OrdinalIgnoreCase)
                         || e.MemberPath.Equals(propertyName, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        /// <summary>Lấy thông báo lỗi đầu tiên của thuộc tính <paramref name="propertyName"/> (hoặc <c>null</c> nếu hợp lệ).</summary>
        public string? GetError(string propertyName)
        {
            IReadOnlyList<FieldValidationError> matches = GetErrors(propertyName);
            return matches.Count > 0 ? matches[0].ErrorMessage : null;
        }

        /// <summary>Ghép tất cả thông báo lỗi thành một chuỗi duy nhất để hiển thị lên UI hoặc log.</summary>
        public string ToMessageString(string? separator = null) =>
            string.Join(separator ?? Environment.NewLine, _errors.Select(e => e.ErrorMessage));

        /// <summary>Ném <see cref="ClassValidationException"/> nếu kết quả có ít nhất một lỗi.</summary>
        public void ThrowIfInvalid()
        {
            if (!IsValid)
                throw new ClassValidationException(this);
        }
    }
}
