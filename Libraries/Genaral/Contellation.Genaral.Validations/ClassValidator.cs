// Thêm mới: Bộ kiểm tra class dựa trên Attribute (System.ComponentModel.DataAnnotations và Attribute nội bộ),
// tự định dạng {0} theo [Display]/[DisplayName]/tên thuộc tính, hỗ trợ kiểm tra lồng nhau và chống vòng lặp vô hạn.
using System.Collections;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Contellation.Genaral.Validations
{
    /// <summary>
    /// Bộ kiểm tra dữ liệu của class dựa trên các Attribute gắn trên thuộc tính (thuần .NET BCL, 0 thư viện ngoài).
    /// </summary>
    public static class ClassValidator
    {
        /// <summary>
        /// Kiểm tra toàn bộ thuộc tính có gắn <see cref="ValidationAttribute"/> trên <paramref name="instance"/>.
        /// </summary>
        /// <param name="instance">Đối tượng cần kiểm tra.</param>
        /// <param name="validateNested"><c>true</c> để tự động kiểm tra đệ quy các đối tượng và danh sách con.</param>
        public static ValidationSummary Validate(object instance, bool validateNested = true)
        {
            if (instance is null)
                throw new ArgumentNullException(nameof(instance), "Đối tượng cần kiểm tra không được null.");

            var errors = new List<FieldValidationError>();
            var visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
            ValidateObjectInternal(instance, string.Empty, validateNested, visited, errors);
            return new ValidationSummary(errors);
        }

        /// <summary>
        /// Kiểm tra riêng một thuộc tính theo tên <paramref name="propertyName"/> trên <paramref name="instance"/>.
        /// </summary>
        public static ValidationSummary ValidateProperty(object instance, string propertyName)
        {
            if (instance is null)
                throw new ArgumentNullException(nameof(instance), "Đối tượng cần kiểm tra không được null.");
            if (string.IsNullOrWhiteSpace(propertyName))
                throw new ArgumentException("Tên thuộc tính không được để trống.", nameof(propertyName));

            PropertyInfo? prop = instance.GetType().GetProperty(
                propertyName,
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

            if (prop is null || !prop.CanRead || prop.GetIndexParameters().Length > 0)
                throw new ArgumentException($"Không tìm thấy thuộc tính công khai '{propertyName}' trên kiểu '{instance.GetType().Name}'.", nameof(propertyName));

            var errors = new List<FieldValidationError>();
            ValidateSingleProperty(instance, prop, prop.Name, errors);
            return new ValidationSummary(errors);
        }

        /// <summary>
        /// Kiểm tra đối tượng theo mẫu Try-pattern; trả về <c>true</c> nếu hợp lệ và xuất danh sách lỗi qua <paramref name="errors"/>.
        /// </summary>
        public static bool TryValidate(object instance, out List<FieldValidationError> errors, bool validateNested = true)
        {
            ValidationSummary summary = Validate(instance, validateNested);
            errors = new List<FieldValidationError>(summary.Errors);
            return summary.IsValid;
        }

        private static void ValidateObjectInternal(
            object instance,
            string prefixPath,
            bool validateNested,
            HashSet<object> visited,
            List<FieldValidationError> errors)
        {
            // Chống tràn ngăn xếp khi đồ thị đối tượng có tham chiếu vòng (A -> B -> A).
            if (!visited.Add(instance))
                return;

            Type type = instance.GetType();
            PropertyInfo[] properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (PropertyInfo prop in properties)
            {
                if (!prop.CanRead || prop.GetIndexParameters().Length > 0)
                    continue;

                string memberPath = string.IsNullOrEmpty(prefixPath) ? prop.Name : $"{prefixPath}.{prop.Name}";
                object? value = ValidateSingleProperty(instance, prop, memberPath, errors);

                if (value is null)
                    continue;

                bool hasNestedAttribute = prop.IsDefined(typeof(ValidateNestedAttribute), inherit: true);
                if (!validateNested && !hasNestedAttribute)
                    continue;

                if (IsSimpleType(value.GetType()))
                    continue;

                if (value is IEnumerable enumerable)
                {
                    int index = 0;
                    foreach (object? item in enumerable)
                    {
                        if (item is not null && !IsSimpleType(item.GetType()))
                        {
                            ValidateObjectInternal(item, $"{memberPath}[{index}]", validateNested, visited, errors);
                        }
                        index++;
                    }
                }
                else
                {
                    ValidateObjectInternal(value, memberPath, validateNested, visited, errors);
                }
            }

            // Hỗ trợ quy tắc kiểm tra liên trường chuẩn .NET (IValidatableObject).
            if (instance is IValidatableObject standardValidatable)
            {
                var context = new ValidationContext(instance);
                foreach (ValidationResult? vr in standardValidatable.Validate(context))
                {
                    if (vr is null || vr == ValidationResult.Success)
                        continue;

                    string member = vr.MemberNames?.FirstOrDefault() ?? type.Name;
                    string path = string.IsNullOrEmpty(prefixPath) ? member : $"{prefixPath}.{member}";
                    errors.Add(new FieldValidationError(member, member, vr.ErrorMessage ?? "Dữ liệu không hợp lệ.", path));
                }
            }

            // Hỗ trợ quy tắc kiểm tra liên trường nội bộ Contellation (In_ValidatableObject).
            if (instance is In_ValidatableObject customValidatable)
            {
                foreach (FieldValidationError err in customValidatable.Validate())
                {
                    if (err is null) continue;
                    string path = string.IsNullOrEmpty(prefixPath) ? err.MemberPath : $"{prefixPath}.{err.MemberPath}";
                    errors.Add(new FieldValidationError(err.PropertyName, err.DisplayName, err.ErrorMessage, path, err.AttemptedValue));
                }
            }
        }

        private static object? ValidateSingleProperty(
            object instance,
            PropertyInfo prop,
            string memberPath,
            List<FieldValidationError> errors)
        {
            object? value = prop.GetValue(instance);
            string displayName = ResolveDisplayName(prop);
            object[] attrs = prop.GetCustomAttributes(typeof(ValidationAttribute), inherit: true);

            if (attrs.Length == 0)
                return value;

            var context = new ValidationContext(instance)
            {
                MemberName = prop.Name,
                DisplayName = displayName
            };

            foreach (ValidationAttribute attr in attrs.OfType<ValidationAttribute>())
            {
                ValidationResult? result;

                // Xử lý rõ trường hợp chuỗi toàn khoảng trắng cho [Required] khi AllowEmptyStrings = false.
                if (attr is RequiredAttribute req && !req.AllowEmptyStrings && value is string str && string.IsNullOrWhiteSpace(str))
                {
                    result = new ValidationResult(req.FormatErrorMessage(displayName), new[] { prop.Name });
                }
                else
                {
                    result = attr.GetValidationResult(value, context);
                }

                if (result is not null && result != ValidationResult.Success)
                {
                    string message = string.IsNullOrWhiteSpace(result.ErrorMessage)
                        ? attr.FormatErrorMessage(displayName)
                        : result.ErrorMessage;

                    errors.Add(new FieldValidationError(prop.Name, displayName, message, memberPath, value));
                }
            }

            return value;
        }

        /// <summary>
        /// Lấy tên hiển thị ưu tiên từ <see cref="DisplayAttribute"/>, tiếp đến <see cref="DisplayNameAttribute"/>, cuối cùng là tên thuộc tính.
        /// </summary>
        private static string ResolveDisplayName(PropertyInfo prop)
        {
            DisplayAttribute? display = prop.GetCustomAttribute<DisplayAttribute>(inherit: true);
            string? name = display?.GetName();
            if (!string.IsNullOrWhiteSpace(name))
                return name;

            DisplayNameAttribute? displayName = prop.GetCustomAttribute<DisplayNameAttribute>(inherit: true);
            if (!string.IsNullOrWhiteSpace(displayName?.DisplayName))
                return displayName.DisplayName;

            return prop.Name;
        }

        private static bool IsSimpleType(Type type)
        {
            Type actual = Nullable.GetUnderlyingType(type) ?? type;
            return actual.IsPrimitive
                || actual.IsEnum
                || actual == typeof(string)
                || actual == typeof(decimal)
                || actual == typeof(DateTime)
                || actual == typeof(DateTimeOffset)
                || actual == typeof(TimeSpan)
                || actual == typeof(Guid)
                || actual == typeof(Uri)
                || actual == typeof(Type)
                || actual == typeof(byte[]);
        }
    }

    /// <summary>
    /// Lớp dịch vụ triển khai <see cref="In_ClassValidator"/> phục vụ tiêm phụ thuộc (DI) và kiểm thử đơn vị.
    /// </summary>
    public sealed class ClassValidatorService : In_ClassValidator
    {
        /// <inheritdoc />
        public ValidationSummary Validate(object instance, bool validateNested = true) =>
            ClassValidator.Validate(instance, validateNested);

        /// <inheritdoc />
        public ValidationSummary ValidateProperty(object instance, string propertyName) =>
            ClassValidator.ValidateProperty(instance, propertyName);

        /// <inheritdoc />
        public bool TryValidate(object instance, out List<FieldValidationError> errors, bool validateNested = true) =>
            ClassValidator.TryValidate(instance, out errors, validateNested);
    }
}
