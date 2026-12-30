// Thêm mới: Mô hình tham số SQL có kiểu an toàn dùng cho truy vấn tham số hóa (RPC sp_executesql) nhằm chống SQL Injection.
using System.Collections.Concurrent;
using System.Reflection;

namespace Contellation.Genaral.Servers.Tds
{
    /// <summary>
    /// Đại diện một tham số đầu vào cho câu lệnh SQL tham số hóa (chống SQL Injection).
    /// </summary>
    public sealed class SqlServerParameter
    {
        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> _readablePropsCache = new();

        /// <summary>Tên tham số (tự động chuẩn hóa có tiền tố <c>@</c>).</summary>
        public string Name { get; }

        /// <summary>Giá trị tham số (<c>null</c> hoặc <see cref="DBNull.Value"/> sẽ được gửi thành SQL NULL).</summary>
        public object? Value { get; }

        /// <summary>Kiểu CLR khai báo của tham số, dùng để gửi SQL NULL đúng kiểu dữ liệu.</summary>
        // Thêm mới: Giữ kiểu khai báo vì giá trị null làm mất thông tin kiểu khi đóng gói.
        public Type? DeclaredType { get; }

        /// <summary>Độ dài tối đa tùy chọn cho kiểu chuỗi/nhị phân (để trống sẽ tự suy diễn).</summary>
        public int? Size { get; }

        /// <summary>
        /// Khởi tạo một tham số SQL mới.
        /// </summary>
        /// <param name="name">Tên tham số (có hoặc không có dấu <c>@</c> đều được).</param>
        /// <param name="value">Giá trị của tham số.</param>
        /// <param name="size">Kích thước tùy chọn.</param>
        public SqlServerParameter(string name, object? value, int? size = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Tên tham số SQL không được để trống.", nameof(name));

            string trimmed = name.Trim();
            Name = trimmed.StartsWith('@') ? trimmed : "@" + trimmed;
            Value = value;
            Size = size;
        }

        /// <summary>Khởi tạo tham số SQL có kèm kiểu CLR khai báo, kể cả khi giá trị là null.</summary>
        /// <param name="name">Tên tham số.</param>
        /// <param name="value">Giá trị của tham số.</param>
        /// <param name="declaredType">Kiểu CLR khai báo của tham số.</param>
        /// <param name="size">Kích thước tùy chọn.</param>
        // Thêm mới: Cho phép chỉ định kiểu tham số null mà không thay đổi hàm khởi tạo cũ.
        public SqlServerParameter(string name, object? value, Type declaredType, int? size = null)
            : this(name, value, size)
        {
            ArgumentNullException.ThrowIfNull(declaredType);
            DeclaredType = Nullable.GetUnderlyingType(declaredType) ?? declaredType;
        }

        // Thêm mới: Giữ lại tham số đã định kiểu khi truyền qua từ điển của bộ sinh truy vấn.
        private static SqlServerParameter FromDictionaryEntry(string name, object? value)
            => value is SqlServerParameter typed
                ? (typed.DeclaredType is null
                    ? new SqlServerParameter(name, typed.Value, typed.Size)
                    : new SqlServerParameter(name, typed.Value, typed.DeclaredType, typed.Size))
                : new SqlServerParameter(name, value);

        /// <summary>
        /// Chuyển đổi linh hoạt đầu vào tham số từ: <c>null</c>, <see cref="IEnumerable{SqlServerParameter}"/>,
        /// <see cref="IDictionary{String, Object}"/> hoặc object vô danh (<c>new { Id = 1, Name = "A" }</c>).
        /// </summary>
        public static IReadOnlyList<SqlServerParameter> FromObject(object? parameters)
        {
            if (parameters is null)
                return Array.Empty<SqlServerParameter>();

            if (parameters is IReadOnlyList<SqlServerParameter> readyList)
                return readyList;

            if (parameters is IEnumerable<SqlServerParameter> paramSeq)
                return paramSeq.ToList();

            if (parameters is IDictionary<string, object?> dict)
            {
                var list = new List<SqlServerParameter>(dict.Count);
                foreach (var kv in dict)
                    // Sửa: Nhận cả tham số có kiểu tường minh từ từ điển.
                    list.Add(FromDictionaryEntry(kv.Key, kv.Value));
                return list;
            }

            if (parameters is IReadOnlyDictionary<string, object?> roDict)
            {
                var list = new List<SqlServerParameter>(roDict.Count);
                foreach (var kv in roDict)
                    // Sửa: Nhận cả tham số có kiểu tường minh từ từ điển chỉ đọc.
                    list.Add(FromDictionaryEntry(kv.Key, kv.Value));
                return list;
            }

            // Hỗ trợ object vô danh hoặc POCO: new { Code = "ABC", Status = 1 }
            PropertyInfo[] props = _readablePropsCache.GetOrAdd(
                parameters.GetType(),
                t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanRead && p.GetIndexParameters().Length == 0).ToArray());

            var result = new List<SqlServerParameter>(props.Length);
            foreach (PropertyInfo prop in props)
            {
                // Sửa: Lưu kiểu thuộc tính để tham số null (ví dụ byte[]?) vẫn được khai báo đúng trong SQL Server.
                result.Add(new SqlServerParameter(prop.Name, prop.GetValue(parameters), prop.PropertyType));
            }
            return result;
        }
    }
}
