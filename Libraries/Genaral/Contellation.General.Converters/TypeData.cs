using System.Data;
using System.Reflection;

namespace Contellation.General.Converters
{
    public static class TypeData
    {
        /// <summary>
        /// Chuyển đổi một danh sách các đối tượng kiểu T thành một DataTable.
        /// </summary>
        /// <typeparam name="T">Kiểu của đối tượng trong danh sách</typeparam>
        /// <param name="list">Danh sách các đối tượng</param>
        /// <returns>DataTable chứa dữ liệu từ danh sách</returns>
        public static DataTable ConvertListToDataTable<T>(IList<T> list)
        {
            // Tạo một DataTable mới
            DataTable dt = new DataTable();

            // Nếu danh sách rỗng, trả về DataTable trống
            if (list == null || list.Count <= 0) { return dt; }

            // Lấy tất cả properties công khai của T
            PropertyInfo[] properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);

            // Tạo cột cho DataTable
            foreach (PropertyInfo prop in properties)
            {
                // Lấy kiểu nullable nếu có
                Type? propertyType = prop.PropertyType;
                // Nếu property là Nullable<T>, lấy underlying type
                if (propertyType.IsGenericType && propertyType.GetGenericTypeDefinition() == typeof(Nullable<>))
                {
                    // Lấy underlying type của Nullable<T>
                    propertyType = Nullable.GetUnderlyingType(propertyType) ?? typeof(object);
                }
                // Nếu property là reference type, sử dụng typeof(object) để tránh lỗi khi thêm vào DataTable
                Type columnType = propertyType.IsValueType ? propertyType : typeof(object);
                // Thêm cột vào DataTable với tên property và kiểu dữ liệu tương ứng
                dt.Columns.Add(prop.Name, columnType);
            }

            // Đổ dữ liệu
            foreach (T Item in list)
            {
                // Tạo một DataRow mới
                DataRow row = dt.NewRow();
                // Gán giá trị cho từng cột từ properties của Item
                foreach (PropertyInfo prop in properties)
                {
                    // Nếu giá trị là null, gán DBNull.Value để tránh lỗi khi thêm vào DataTable
                    row[prop.Name] = prop.GetValue(Item, null) ?? DBNull.Value;
                }
                // Thêm DataRow vào DataTable
                dt.Rows.Add(row);
            }

            // Trả về DataTable đã được tạo
            return dt;
        }

        /// <summary>
        /// Chuyển đổi một DataTable thành một danh sách các đối tượng kiểu T.
        /// </summary>
        /// <typeparam name="T">Kiểu của đối tượng trong danh sách</typeparam>
        /// <param name="dataTable">DataTable chứa dữ liệu</param>
        /// <returns>Danh sách các đối tượng kiểu T</returns>
        public static List<T?> ConvertDataToList<T>(DataTable dataTable) where T : new()
        {
            // Tạo một danh sách để chứa các đối tượng T
            List<T?> list = new List<T?>();

            // Nếu DataTable null hoặc không có hàng nào, trả về danh sách rỗng
            if (dataTable == null || dataTable.Rows.Count == 0) { return list; }


            // Lấy tất cả properties công khai của T
            PropertyInfo[] properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);

            // Duyệt qua từng DataRow trong DataTable
            foreach (DataRow row in dataTable.Rows)
            {
                // Tạo một đối tượng mới của T
                T obj = new T();

                // Duyệt qua từng property của T
                foreach (PropertyInfo prop in properties)
                {
                    // Kiểm tra xem DataTable có chứa cột với tên property hay không
                    if (dataTable.Columns.Contains(prop.Name))
                    {
                        // Lấy giá trị từ DataRow
                        object value = row[prop.Name];

                        // Nếu giá trị không phải là DBNull, gán giá trị cho property
                        if (value != DBNull.Value)
                        {
                            // Lấy kiểu dữ liệu của property
                            Type propType = prop.PropertyType;

                            // Nếu property là Nullable<T>, lấy underlying type để chuyển đổi giá trị
                            Type? underlyingType = null;

                            // Kiểm tra nếu property là Nullable<T>
                            if (propType.IsGenericType && propType.GetGenericTypeDefinition() == typeof(Nullable<>))
                            {
                                // Lấy underlying type của Nullable<T>
                                underlyingType = Nullable.GetUnderlyingType(propType);
                            }
                            try
                            {
                                // Chuyển đổi giá trị sang kiểu dữ liệu của property (hoặc underlying type nếu là Nullable<T>)
                                object sefevalue = Convert.ChangeType(value, underlyingType ?? propType);
                                // Gán giá trị đã chuyển đổi cho property của đối tượng
                                prop.SetValue(obj, sefevalue);
                            }
                            catch
                            {
                                // if conversion fails, skip setting this property
                                // log here if needed
                                //continue;
                            }
                        }
                    }
                }
                list.Add(obj);
            }

            // Trả về danh sách các đối tượng T đã được tạo từ DataTable
            return list;
        }
    }
}
