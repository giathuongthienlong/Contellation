# SQLServer

Thư mục này là phần kết nối SQL Server của `Contellation.Genaral.Connect`. Nó gồm hai phần chính:

| Thành phần | File | Vai trò |
|---|---|---|
| Tạo chuỗi kết nối | `../Connect.cs` | Dựng connection string (Windows Authentication hoặc SQL Authentication) và khởi tạo `SqlExecute`. |
| Dựng câu lệnh SQL | `QuerySQLServer.cs` | Lớp static `QuerySQLServer`, tự sinh câu SELECT / INSERT / UPDATE / DELETE / EXEC từ một object (entity). |
| Thực thi câu lệnh | `SqlExecute.cs` | Mở kết nối, chạy câu SQL bất đồng bộ (async) và trả kết quả dạng `DataTable`, `DataSet`, object hoặc danh sách. |

## Tính năng

- Hỗ trợ Windows Authentication và SQL Server Authentication.
- Tự sinh câu SQL từ entity: tên bảng lấy theo tên lớp (bỏ tiền tố `En_`, ví dụ `En_DA` thành bảng `DA`), tên cột lấy theo tên property.
- Chỉ những property có giá trị (khác `null` và khác chuỗi rỗng) mới được đưa vào câu lệnh.
- `BuildSelect` hỗ trợ `TOP`, chọn cột, `JOIN`, `ORDER BY` và phân trang `OFFSET ... FETCH`.
- `BuildUpdate` và `BuildDelete` có hai kiểu: theo khóa chính hoặc theo điều kiện từ một entity khác.
- `BuildDeleteByCondition` từ chối chạy khi không có điều kiện, để tránh xóa cả bảng.
- Hỗ trợ `OUTPUT` cho INSERT / UPDATE / DELETE.
- Gọi stored procedure bằng `BuildExecute`. Giá trị `null` hoặc chuỗi rỗng được đổi thành `NULL`.
- Chuỗi được viết dạng `N'...'` (Unicode, dấu `'` được nhân đôi), `bool` thành `1/0`, `enum` thành số, `DateTime` thành `yyyy-MM-dd HH:mm:ss`.
- Thực thi đa dạng: lấy `DataTable`, `DataSet`, danh sách object, một giá trị đơn, chạy lệnh không trả dữ liệu, và `SqlBulkCopy` để chèn hàng loạt.

## Hướng dẫn sử dụng

### 1. Tạo chuỗi kết nối

`StringConnectSqlServer` nhận một mảng chuỗi. Phần tử đầu tiên chọn kiểu đăng nhập:

```csharp
var connect = new Connect();

// Windows Authentication: ["0", server, database]
connect.StringConnectSqlServer(new[] { "0", "localhost", "MyDatabase" });
// Server=localhost;Database=MyDatabase;Trusted_Connection = true

// SQL Server Authentication: ["1", server, database, user, password]
connect.StringConnectSqlServer(new[] { "1", "localhost", "MyDatabase", "sa", "your_password" });
// Server=localhost;Database=MyDatabase;User ID=sa;Password=your_password
```

Nếu mảng không đúng định dạng, `StringConnect` sẽ là `"Unable to determine the data connection type."`. Sau khi gọi, `connect.SqlExecute` đã sẵn sàng để chạy câu lệnh.

### 2. Dựng câu lệnh SQL bằng `QuerySQLServer`

```csharp
// ===== SELECT =====
var condition = new En_DA { CO_DACode = "test", Status = 1 };
string select = QuerySQLServer.BuildSelect(condition);
// SELECT * FROM [DA] WHERE [CO_DACode] = N'test' AND [Status] = 1

// SELECT có chọn cột, TOP, JOIN, ORDER BY
string select2 = QuerySQLServer.BuildSelect(
    condition,
    columns: new[] { "CO_DACode", "Status" },
    top: 10,
    orderBy: "[CO_DACode] ASC");

// SELECT phân trang (bắt buộc có orderBy)
string paged = QuerySQLServer.BuildSelect(
    condition,
    orderBy: "[CO_DACode] ASC",
    pageNumber: 2,      // trang bắt đầu từ 1
    pageSize: 20);

// ===== INSERT VALUES =====
string insert = QuerySQLServer.BuildInsert(entity);

// ===== INSERT SELECT =====
string insertSelect = QuerySQLServer.BuildInsertSelect(entity, "CO_DA_Temp", condition);

// ===== UPDATE =====
string update1 = QuerySQLServer.BuildUpdate(entity, primaryKey: "CO_DACode"); // theo khóa chính
string update2 = QuerySQLServer.BuildUpdate(entity, condition);               // theo điều kiện

// ===== DELETE =====
string delete1 = QuerySQLServer.BuildDelete(entity, primaryKey: "CO_DACode");
string delete2 = QuerySQLServer.BuildDeleteByCondition(condition);

// ===== EXECUTE STORED PROCEDURE =====
var spParam = new { CO_DACode = "test", UserName = "admin", IsActive = 1 };
string exec = QuerySQLServer.BuildExecute("usp_UpdateCO_DA", spParam);
// EXEC usp_UpdateCO_DA @CO_DACode = N'test', @UserName = N'admin', @IsActive = 1
```

Có thể truyền thêm `tableName` để đặt tên bảng thủ công, và `outputClause` (ví dụ `"OUTPUT INSERTED.Id"`) cho INSERT / UPDATE / DELETE.

### 3. Thực thi câu lệnh bằng `SqlExecute`

```csharp
var db = connect.SqlExecute!;

// Lấy dữ liệu dạng bảng
DataTable dt = await db.GetDataTableAsync(select);
DataSet ds = await db.GetDataSetTableAsync("SELECT * FROM [DA]; SELECT * FROM [Users]");

// Lấy danh sách object, cột khớp với property theo tên (không phân biệt hoa thường)
List<En_DA> all = await db.GetListData<En_DA>(select);

// Map từng dòng sang object bằng DataReader, cần truyền hàm tạo object
IList<En_DA?> list = await db.GetDataReader(select, () => new En_DA());
En_DA? one = await db.GetDataReaderSingle(select, () => new En_DA());

// Chạy lệnh không trả dữ liệu (mặc định ExecuteNonQuery, trả về số dòng bị ảnh hưởng)
await db.ExecuteData(insert);

// Lấy một giá trị đơn (dòng đầu, cột đầu)
object count = await db.ExecuteData("SELECT COUNT(*) FROM [DA]", "ExecuteScalar");

// Chèn hàng loạt
await db.ExecBulkCopy(listEntities, "DA");
```

Lưu ý: `type` của `ExecuteData` chỉ nhận `"ExecuteNonQuery"` hoặc `"ExecuteScalar"`, giá trị khác sẽ ném `ArgumentException`.

## Lưu ý

- Giá trị được ghép thẳng vào câu SQL (chỉ escape dấu `'` với chuỗi), không dùng tham số. Hãy chỉ dùng cho dữ liệu đáng tin cậy hoặc kiểm tra dữ liệu đầu vào trước khi đưa vào.
- `BuildUpdate` bỏ qua các property rỗng, nên không thể dùng nó để đặt một cột về chuỗi rỗng.
- Lưu `StringConnect` có mật khẩu trong mã nguồn hoặc repo công khai là không an toàn, hãy lấy từ cấu hình hoặc biến môi trường.
