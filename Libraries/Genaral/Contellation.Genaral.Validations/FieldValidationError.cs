// Thêm mới: Mô tả một lỗi kiểm tra dữ liệu của thuộc tính (kèm đường dẫn đầy đủ cho đối tượng lồng nhau) để hiển thị rõ ràng cho người dùng.
namespace Contellation.Genaral.Validations
{
    /// <summary>
    /// Thông tin chi tiết của một lỗi kiểm tra dữ liệu (validation) gắn với thuộc tính hoặc đối tượng.
    /// </summary>
    public sealed class FieldValidationError
    {
        /// <summary>Tên thuộc tính bị lỗi (ví dụ <c>Code</c>).</summary>
        public string PropertyName { get; }

        /// <summary>Tên hiển thị lấy từ <c>[Display(Name = ...)]</c> hoặc <c>[DisplayName(...)]</c>; mặc định bằng <see cref="PropertyName"/>.</summary>
        public string DisplayName { get; }

        /// <summary>Thông báo lỗi đã định dạng sẵn <c>{0}</c> theo <see cref="DisplayName"/>.</summary>
        public string ErrorMessage { get; }

        /// <summary>Đường dẫn đầy đủ tới trường bị lỗi khi kiểm tra lồng nhau (ví dụ <c>Order.Items[0].Code</c>).</summary>
        public string MemberPath { get; }

        /// <summary>Giá trị thực tế gây ra lỗi (có thể <c>null</c>).</summary>
        public object? AttemptedValue { get; }

        /// <summary>Khởi tạo một bản ghi lỗi kiểm tra dữ liệu.</summary>
        public FieldValidationError(
            string propertyName,
            string displayName,
            string errorMessage,
            string? memberPath = null,
            object? attemptedValue = null)
        {
            PropertyName = propertyName ?? string.Empty;
            DisplayName = string.IsNullOrEmpty(displayName) ? PropertyName : displayName;
            ErrorMessage = errorMessage ?? string.Empty;
            MemberPath = string.IsNullOrEmpty(memberPath) ? PropertyName : memberPath;
            AttemptedValue = attemptedValue;
        }

        /// <summary>Trả về chuỗi thông báo lỗi kèm đường dẫn thành viên nếu có.</summary>
        public override string ToString() =>
            string.IsNullOrEmpty(MemberPath) ? ErrorMessage : $"{MemberPath}: {ErrorMessage}";
    }
}
