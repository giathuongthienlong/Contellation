using Contellation.General.Converters;
using Contellation.General.Interfaces.Server;
using System.Data;
using System.Data.SqlClient;
using System.Reflection;

namespace Contellation.Genaral.Connect.SQLServer
{
    internal class SqlExecute : In_SqlExecute
    {
        private readonly string Connect;

        public SqlExecute(string connectionString)
        {
            Connect = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        public async Task<DataTable> GetDataTableAsync(string sql)
        {
            DataTable dt = new DataTable();
            using (SqlConnection con = new SqlConnection(Connect))
            {
                await con.OpenAsync();

                SqlDataAdapter da = new SqlDataAdapter(sql, con)!;
                da.Fill(dt);

                await con.CloseAsync();
            }
            ;
            return dt;
        }

        public async Task<DataSet> GetDataSetTableAsync(string sql)
        {
            DataSet ds = new DataSet();

            using (SqlConnection con = new SqlConnection(Connect))
            {
                await con.OpenAsync();

                SqlDataAdapter da = new SqlDataAdapter(sql, con);
                da.Fill(ds);

                await con.CloseAsync();
            }

            return ds;
        }

        public async Task<T?> GetData<T>(string sql)
        {
            T? row = default(T?);
            using (SqlConnection con = new SqlConnection(Connect))
            {
                await con.OpenAsync();

                using SqlCommand cmd = new SqlCommand(sql, con);

                row = (T?)await cmd.ExecuteScalarAsync();

                await con.CloseAsync();
            }
            ;
            return row;
        }

        public async Task<IList<T?>> GetDataReader<T>(string sql, Func<T> factory)
        {
            List<T?> data = new List<T?>();

            using (SqlConnection con = new SqlConnection(Connect))
            {
                await con.OpenAsync();

                using (SqlCommand cmd = new SqlCommand(sql, con))
                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    var columnNames = GetColumnNames(reader);

                    while (await reader.ReadAsync())
                    {
                        data.Add(MapToObject(reader, columnNames, factory));
                    }
                }

                await con.CloseAsync();
            }

            return data;
        }

        public async Task<T?> GetDataReaderSingle<T>(string sql, Func<T> factory)
        {
            using (SqlConnection con = new SqlConnection(Connect))
            {
                await con.OpenAsync();

                using (SqlCommand cmd = new SqlCommand(sql, con))
                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        var columnNames = GetColumnNames(reader);
                        return MapToObject(reader, columnNames, factory);
                    }
                }
                await con.CloseAsync();
            }

            return default;
        }

        //public async Task<IList<T?>> GetDataReader<T>(string sql, Func<T> factory)
        //{
        //    List<T?> data = new List<T?>();

        //    using (SqlConnection con = new SqlConnection(Connect))
        //    {
        //        await con.OpenAsync();

        //        using (SqlCommand cmd = new SqlCommand(sql, con))
        //        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
        //        {
        //            var columnNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        //            for (int i = 0; i < reader.FieldCount; i++)
        //                columnNames.Add(reader.GetName(i));

        //            while (await reader.ReadAsync())
        //            {
        //                T obj = factory();   // <-- tạo object bằng factory thay vì new T()

        //                foreach (PropertyInfo prop in typeof(T).GetProperties())
        //                {
        //                    if (!prop.CanWrite) continue;

        //                    if (columnNames.Contains(prop.Name))
        //                    {
        //                        object? value = reader[prop.Name];
        //                        if (value != DBNull.Value && value != null)
        //                        {
        //                            object? convertedValue = ChangeTypeSafe(value, prop.PropertyType);
        //                            prop.SetValue(obj, convertedValue);
        //                        }
        //                    }
        //                }
        //                data.Add(obj);
        //            }
        //        }
        //        await con.CloseAsync();
        //    }

        //    return data;
        //}

        public async Task<List<T>> GetListData<T>(string sql)
        {
            DataTable dt = new DataTable();
            // Khởi tạo danh sách để chứa các đối tượng T
            List<T> list = new List<T>();
            try
            {
                // Lấy DataTable từ cơ sở dữ liệu bằng câu lệnh SQL
                await GetDataTableAsync(sql);
                // Duyệt qua từng DataRow trong DataTable và chuyển đổi thành đối tượng T
                foreach (DataRow row in dt.Rows)
                {
                    // Chuyển đổi DataRow thành đối tượng T
                    T item = GetItem<T>(row);

                    // Thêm đối tượng vào danh sách
                    list.Add(item);
                }
            }
            catch (Exception ex)
            {
                // Log the exception or handle it as needed
                Console.WriteLine(ex.Message);
            }

            // Trả về danh sách các đối tượng T đã được tạo từ DataTable
            return list;
        }

        public async Task<object> ExecuteData(string sql, string type = "ExecuteNonQuery")
        {
            object? a = null;

            using (SqlConnection con = new SqlConnection(Connect))
            {
                await con.OpenAsync();

                SqlCommand cmd = new SqlCommand(sql, con);

                switch (type)
                {
                    case "ExecuteNonQuery":
                        a = await cmd.ExecuteNonQueryAsync();
                        break;
                    case "ExecuteScalar":
                        a = await cmd.ExecuteScalarAsync();
                        break;
                }

                // Đóng kết nối sau khi thực thi xong
                await con.CloseAsync();
            }

            return a!;
        }

        public async Task ExecBulkCopy<T>(IList<T> list, string destinationTableName)
        {
            // Kiểm tra nếu danh sách rỗng hoặc null, trả về true hoặc ném ngoại lệ tùy yêu cầu
            if (list == null || list.Count == 0)
            {
                return; // hoặc throw exception tùy yêu cầu
            }

            if (string.IsNullOrWhiteSpace(destinationTableName))
            {
                destinationTableName = typeof(T).Name;
                // Nếu muốn thêm "s" cho giống chuẩn: destinationTableName = typeof(T).Name + "s";
            }

            // Chuyển IList<T> thành DataTable
            DataTable dt = TypeData.ConvertListToDataTable(list.ToList());

            // Mở kết nối đến cơ sở dữ liệu
            using (SqlConnection conn = new SqlConnection(Connect))
            {
                //
                // Mở kết nối một cách bất đồng bộ
                await conn.OpenAsync();

                // Sử dụng SqlBulkCopy để chèn dữ liệu từ DataTable vào bảng đích
                using (SqlBulkCopy bulkCopy = new SqlBulkCopy(conn))
                {
                    // Đặt tên bảng đích
                    bulkCopy.DestinationTableName = destinationTableName;

                    // Tùy chọn: nếu muốn mapping rõ ràng tên cột
                    // bulkCopy.ColumnMappings.Add("PropertyName", "ColumnNameInDB");

                    // Thực hiện chèn dữ liệu từ DataTable vào bảng đích một cách bất đồng bộ
                    await bulkCopy.WriteToServerAsync(dt);
                }
                // Đóng kết nối một cách bất đồng bộ
                await conn.CloseAsync();
            }
        }

        public async Task<T> Field<T>(string sql)
        {
            // Khởi tạo biến result để lưu kết quả truy vấn
            SqlConnection con = new SqlConnection(Connect);

            // Mở kết nối một cách bất đồng bộ
            await con.OpenAsync();

            // Tạo một SqlCommand để thực thi câu lệnh SQL
            SqlCommand cmd = new SqlCommand(sql, con);

            // Thực thi câu lệnh SQL và lấy giá trị đầu tiên (ExecuteScalarAsync)
            var result = await cmd.ExecuteScalarAsync();

            // Đóng kết nối sau khi thực thi xong
            await con.CloseAsync();

            // Chuyển đổi kết quả thành kiểu T và trả về
            return (T)Convert.ChangeType(result!, typeof(T));
        }

        #region

        /// <summary>
        /// Chuyển đổi kiểu dữ liệu một cách an toàn, xử lý cả trường hợp nullable và giá trị DBNull
        /// </summary>
        /// <param name="value"> Giá trị cần chuyển đổi </param>
        /// <param name="targetType"> Kiểu dữ liệu mục tiêu </param>
        /// <returns> Giá trị đã được chuyển đổi </returns>
        private static object? ChangeTypeSafe(object? value, Type targetType)
        {
            // Nếu giá trị là null hoặc DBNull, trả về null (hoặc default cho value type nếu cần)
            if (value == null || value == DBNull.Value)
                return null;

            // Nếu kiểu mục tiêu là nullable, lấy kiểu gốc để chuyển đổi
            // Lấy kiểu gốc nếu là nullable (decimal? → decimal)
            Type underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

            // Nếu giá trị đã có kiểu dữ liệu phù hợp, trả về giá trị đó mà không cần chuyển đổi
            if (underlyingType == value.GetType())
                return value;

            // Chuyển đổi
            return Convert.ChangeType(value, underlyingType);
        }

        /// <summary>
        /// Chuyển đổi một DataRow thành một đối tượng của kiểu T bằng cách ánh xạ các cột trong DataRow với các thuộc tính của T
        /// </summary>
        /// <typeparam name="T"> Kiểu dữ liệu của đối tượng cần tạo </typeparam>
        /// <param name="dr"> DataRow cần chuyển đổi </param>
        /// <returns> Đối tượng của kiểu T </returns>
        private static T GetItem<T>(DataRow dr)
        {
            // Lấy kiểu dữ liệu của T
            Type temp = typeof(T);

            // Tạo một đối tượng mới của T
            T obj = Activator.CreateInstance<T>();

            // Duyệt qua từng cột trong DataRow
            foreach (DataColumn column in dr.Table.Columns)
            {
                // Duyệt qua từng property của T
                foreach (PropertyInfo pro in temp.GetProperties())
                {
                    // Kiểm tra nếu tên property trùng với tên cột trong DataRow
                    if (pro.Name == column.ColumnName)
                    {
                        // Gán giá trị từ DataRow cho property của đối tượng, nếu giá trị không phải là DBNull
                        pro.SetValue(obj, dr[column.ColumnName], null);
                    }
                    else
                    {
                        // Nếu tên property không trùng với tên cột, tiếp tục kiểm tra property tiếp theo
                        continue;
                    }
                }
            }

            // Trả về đối tượng đã được gán giá trị từ DataRow
            return obj;
        }

        private static HashSet<string> GetColumnNames(SqlDataReader reader)
        {
            var columnNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < reader.FieldCount; i++)
            {
                columnNames.Add(reader.GetName(i));
            }
            return columnNames;
        }

        private static T MapToObject<T>(SqlDataReader reader, HashSet<string> columnNames, Func<T> factory)
        {
            T obj = factory();

            foreach (PropertyInfo prop in typeof(T).GetProperties())
            {
                if (!prop.CanWrite) continue;

                if (columnNames.Contains(prop.Name))
                {
                    object? value = reader[prop.Name];
                    if (value != DBNull.Value && value != null)
                    {
                        object? convertedValue = ChangeTypeSafe(value, prop.PropertyType);
                        prop.SetValue(obj, convertedValue);
                    }
                }
            }

            return obj;
        }

        #endregion
    }
}
