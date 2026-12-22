// Thay đổi: Chuẩn hoá biến cục bộ camelCase, sửa typo biến chuyển kiểu và làm gọn chú thích theo CODING_CONVENTIONS.md.
using System.Data;
using System.Reflection;

namespace Contellation.General.Converters
{
    /// <summary>
    /// Chuyển đổi qua lại giữa <see cref="DataTable"/> và danh sách đối tượng CLR.
    /// </summary>
    public static class TypeData
    {
        /// <summary>
        /// Chuyển danh sách đối tượng kiểu <typeparamref name="T"/> thành <see cref="DataTable"/>.
        /// </summary>
        public static DataTable ConvertListToDataTable<T>(IList<T> list)
        {
            var table = new DataTable();
            if (list is null || list.Count <= 0)
                return table;

            PropertyInfo[] properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (PropertyInfo prop in properties)
            {
                Type propertyType = prop.PropertyType;
                if (propertyType.IsGenericType && propertyType.GetGenericTypeDefinition() == typeof(Nullable<>))
                    propertyType = Nullable.GetUnderlyingType(propertyType) ?? typeof(object);

                // Reference type đưa về object để DataTable chấp nhận null an toàn.
                Type columnType = propertyType.IsValueType ? propertyType : typeof(object);
                table.Columns.Add(prop.Name, columnType);
            }

            foreach (T item in list)
            {
                DataRow row = table.NewRow();
                foreach (PropertyInfo prop in properties)
                    row[prop.Name] = prop.GetValue(item, null) ?? DBNull.Value;
                table.Rows.Add(row);
            }

            return table;
        }

        /// <summary>
        /// Chuyển <see cref="DataTable"/> thành danh sách đối tượng kiểu <typeparamref name="T"/>.
        /// </summary>
        public static List<T?> ConvertDataToList<T>(DataTable dataTable) where T : new()
        {
            var list = new List<T?>();
            if (dataTable is null || dataTable.Rows.Count == 0)
                return list;

            PropertyInfo[] properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (DataRow row in dataTable.Rows)
            {
                T obj = new T();
                foreach (PropertyInfo prop in properties)
                {
                    if (!dataTable.Columns.Contains(prop.Name))
                        continue;

                    object value = row[prop.Name];
                    if (value is DBNull)
                        continue;

                    Type propType = prop.PropertyType;
                    Type? underlyingType = null;
                    if (propType.IsGenericType && propType.GetGenericTypeDefinition() == typeof(Nullable<>))
                        underlyingType = Nullable.GetUnderlyingType(propType);

                    try
                    {
                        object safeValue = Convert.ChangeType(value, underlyingType ?? propType);
                        prop.SetValue(obj, safeValue);
                    }
                    catch
                    {
                        // Bỏ qua thuộc tính không chuyển được kiểu để không làm hỏng cả dòng dữ liệu.
                    }
                }

                list.Add(obj);
            }

            return list;
        }
    }
}
