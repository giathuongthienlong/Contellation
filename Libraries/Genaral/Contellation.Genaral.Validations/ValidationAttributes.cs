// Thêm mới: Các Attribute và Interface bổ trợ kiểm tra dữ liệu thuần .NET BCL, tương thích hoàn toàn với System.ComponentModel.DataAnnotations.
using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace Contellation.Genaral.Validations
{
    /// <summary>
    /// Kiểm tra giá trị không được rỗng: từ chối <c>null</c>, chuỗi toàn khoảng trắng, <see cref="Guid.Empty"/> và tập hợp rỗng.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
    public sealed class NotEmptyAttribute : ValidationAttribute
    {
        /// <summary>Khởi tạo với thông báo tiếng Việt mặc định có hỗ trợ <c>{0}</c>.</summary>
        public NotEmptyAttribute()
            : base("{0} không được để trống.")
        {
        }

        /// <inheritdoc />
        public override bool IsValid(object? value)
        {
            if (value is null)
                return false;

            if (value is string s)
                return !string.IsNullOrWhiteSpace(s);

            if (value is Guid g)
                return g != Guid.Empty;

            if (value is ICollection collection)
                return collection.Count > 0;

            if (value is IEnumerable enumerable)
            {
                IEnumerator enumerator = enumerable.GetEnumerator();
                try
                {
                    return enumerator.MoveNext();
                }
                finally
                {
                    (enumerator as IDisposable)?.Dispose();
                }
            }

            return true;
        }
    }

    /// <summary>
    /// Đánh dấu thuộc tính kiểu đối tượng hoặc danh sách cần được kiểm tra đệ quy các thuộc tính bên trong.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public sealed class ValidateNestedAttribute : Attribute
    {
    }

    /// <summary>
    /// Giao diện cho phép một class tự định nghĩa thêm quy tắc kiểm tra nghiệp vụ tùy chỉnh (liên trường).
    /// </summary>
    public interface In_ValidatableObject
    {
        /// <summary>Thực thi các quy tắc kiểm tra bổ sung và trả về danh sách lỗi (nếu có).</summary>
        IEnumerable<FieldValidationError> Validate();
    }

    /// <summary>
    /// Giao diện dịch vụ kiểm tra dữ liệu phục vụ tiêm phụ thuộc (DI) và kiểm thử đơn vị.
    /// </summary>
    public interface In_ClassValidator
    {
        /// <summary>Kiểm tra toàn bộ các thuộc tính có gắn Attribute trên <paramref name="instance"/>.</summary>
        ValidationSummary Validate(object instance, bool validateNested = true);

        /// <summary>Kiểm tra riêng một thuộc tính theo tên trên <paramref name="instance"/>.</summary>
        ValidationSummary ValidateProperty(object instance, string propertyName);

        /// <summary>Kiểm tra đối tượng theo mẫu Try-pattern, trả về <c>true</c> nếu hợp lệ.</summary>
        bool TryValidate(object instance, out List<FieldValidationError> errors, bool validateNested = true);
    }
}
