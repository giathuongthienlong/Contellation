# SQLServer

Thư mục này là phần kết nối SQL Server của `Contellation.Genaral.Connect`. Nó gồm ba phần chính:

| Thành phần | File | Vai trò |
|---|---|---|
| Tạo chuỗi kết nối | `../Connect.cs` | Dựng connection string (Windows Authentication hoặc SQL Authentication) và khởi tạo `SqlExecute`. |
| Dựng câu lệnh SQL | `QuerySQLServer.cs` | Lớp static `QuerySQLServer`, tự sinh câu SELECT / INSERT / UPDATE / DELETE / EXEC từ một object (entity). |
| Thực thi câu lệnh | `SqlExecute.cs` | Lớp `SqlExecute` (internal, cài đặt interface `In_SqlExecute`): mở kết nối, chạy câu SQL bất đồng bộ (async) và trả kết quả dạng `DataTable`, `DataSet`, object hoặc danh sách. Dùng thư viện `System.Data.SqlClient`. |

Interface `In_SqlExecute` nằm ở `Contellation.General.Interfaces/Server/In_SqlExecute.cs`. Code bên ngoài lấy đối tượng thực thi qua `connect.SqlExecute` (kiểu `In_SqlExecute?`), nên khi rê chuột vào hàm sẽ thấy mô tả (`summary`) viết ở interface này. Các hàm trong `QuerySQLServer` và `SqlExecute` đều có mô tả và ví dụ dùng bằng tiếng Việt.

## Tính năng

- Hỗ trợ Windows Authentication và SQL Server Authentication.
- Tự sinh câu SQL từ entity: tên bảng lấy theo tên kiểu (tự bỏ tiền tố `In_` hoặc `En_`, ví dụ `En_DA` và `In_DA` đều thành bảng `DA`), tên cột lấy theo tên property. Tên bảng có schema (`dbo.DA`) được tự bọc thành `[dbo].[DA]`.
- Nếu `T` là interface, lấy cả property thừa kế từ interface cha (ví dụ `In_ShipLine` lấy `CreateTime`, `IsDelete` của `In_Base`).
- Chỉ những property có giá trị (khác `null` và khác chuỗi rỗng) mới được đưa vào câu lệnh. Property thừa kế từ interface cha còn bỏ qua cả giá trị mặc định của kiểu không nullable (`false`, `0`, ...), xem mục dưới.
- `BuildSelect` hỗ trợ `TOP`, chọn cột, `JOIN`, `ORDER BY` và phân trang `OFFSET ... FETCH`.
- `BuildUpdate` và `BuildDelete` có hai kiểu: theo khóa chính hoặc theo điều kiện từ một entity khác (`BuildDelete` theo điều kiện là `BuildDeleteByCondition`).
- `BuildUpdate` có thể đặt cột về `NULL` qua tham số `_nullColumns`.
- `BuildDeleteByCondition` từ chối chạy khi không có điều kiện, để tránh xóa cả bảng.
- Hỗ trợ `OUTPUT` cho INSERT / UPDATE / DELETE.
- Gọi stored procedure bằng `BuildExecute`. Giá trị `null` hoặc chuỗi rỗng được đổi thành `NULL`.
- Giá trị được định dạng không phụ thuộc ngôn ngữ của máy (`InvariantCulture`): xem bảng ở mục "Cách giá trị được đổi thành SQL".
- Thực thi đa dạng: lấy `DataTable`, `DataSet`, danh sách object, chạy lệnh không trả dữ liệu, lấy một giá trị đơn, và `SqlBulkCopy` để chèn hàng loạt.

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

Các tham số của `QuerySQLServer` đều có tiền tố `_` (trừ `BuildDelete`), khi truyền theo tên phải viết đúng như vậy, ví dụ `_columns:`, `_orderBy:`.

```csharp
// ===== SELECT =====
var condition = new En_DA { CO_DACode = "test", Status = 1 };
string select = QuerySQLServer.BuildSelect(condition);
// SELECT * FROM [DA] WHERE [CO_DACode] = N'test' AND [Status] = 1

// SELECT có chọn cột, TOP, ORDER BY (JOIN truyền qua _joins)
string select2 = QuerySQLServer.BuildSelect(
    condition,
    _columns: new[] { "CO_DACode", "Status" },
    _top: 10,
    _orderBy: "[CO_DACode] ASC");
// SELECT TOP (10) [CO_DACode], [Status] FROM [DA] WHERE ... ORDER BY [CO_DACode] ASC

// SELECT phân trang (bắt buộc có _orderBy; khi phân trang thì _top bị bỏ qua)
string paged = QuerySQLServer.BuildSelect(
    condition,
    _orderBy: "[CO_DACode] ASC",
    _pageNumber: 2,      // trang bắt đầu từ 1
    _pageSize: 20);
// ... ORDER BY [CO_DACode] ASC OFFSET 20 ROWS FETCH NEXT 20 ROWS ONLY

// ===== INSERT VALUES =====
string insert = QuerySQLServer.BuildInsert(entity);
string insertOut = QuerySQLServer.BuildInsert(entity, _outputClause: "OUTPUT INSERTED.Id");

// ===== INSERT SELECT =====
// Chèn vào bảng [DA] các dòng lấy từ bảng nguồn CO_DA_Temp (cột đích là các property có giá trị của entity)
string insertSelect = QuerySQLServer.BuildInsertSelect(entity, "CO_DA_Temp", condition);

// ===== UPDATE =====
string update1 = QuerySQLServer.BuildUpdate(entity, "CO_DACode"); // theo khóa chính
string update2 = QuerySQLServer.BuildUpdate(entity, condition);   // theo điều kiện

// ===== DELETE =====
string delete1 = QuerySQLServer.BuildDelete(entity, "CO_DACode"); // theo khóa chính
string delete2 = QuerySQLServer.BuildDeleteByCondition(condition);

// ===== EXECUTE STORED PROCEDURE =====
var spParam = new { CO_DACode = "test", UserName = "admin", IsActive = 1 };
string exec = QuerySQLServer.BuildExecute("usp_UpdateCO_DA", spParam);
// EXEC usp_UpdateCO_DA @CO_DACode = N'test', @UserName = N'admin', @IsActive = 1
```

Có thể truyền thêm `_tableName` để đặt tên bảng thủ công, và `_outputClause` (ví dụ `"OUTPUT INSERTED.Id"`) cho INSERT / UPDATE / DELETE.

#### Đặt cột về NULL khi UPDATE

Mặc định property `null` hoặc chuỗi rỗng bị bỏ qua nên không thể dùng nó để xóa dữ liệu của một cột. Muốn đặt cột về `NULL`, liệt kê tên cột trong `_nullColumns` (tham số cuối của cả hai kiểu `BuildUpdate`):

```csharp
var entity = new En_DA { CO_DACode = "test", Name = "Tên mới", Note = null };

// Cập nhật Name và đặt Note về NULL
string sql = QuerySQLServer.BuildUpdate(entity, "CO_DACode", _nullColumns: new[] { "Note" });
// UPDATE [DA] SET [Name] = N'Tên mới', [Note] = NULL WHERE [CO_DACode] = N'test'

// Kiểu theo điều kiện
var set = new En_DA { Status = 2 };
var where = new En_DA { CO_DACode = "test" };
string sql2 = QuerySQLServer.BuildUpdate(set, where, _nullColumns: new[] { "Note" });
// UPDATE [DA] SET [Note] = NULL, [Status] = 2 WHERE [CO_DACode] = N'test'
```

Quy tắc của `_nullColumns`:

- Tên cột không phân biệt hoa thường, có thể viết `"[Note]"`.
- Cột trong `_nullColumns` được ưu tiên hơn giá trị đang có trong entity (cột đó luôn thành `= NULL`).
- Tên không tồn tại, tên trống, hoặc chính khóa chính (kiểu theo khóa chính) sẽ ném `ArgumentException`.
- Cột `NULL` được tính vào "có cột để update": entity rỗng nhưng có `_nullColumns` vẫn sinh được câu lệnh.
- Không truyền `_nullColumns` thì câu lệnh sinh ra không thay đổi so với trước.

#### Tên bảng và tiền tố `In_` / `En_`

Khi không truyền `_tableName`, tên bảng lấy từ `QuerySQLServer.GetTableName`, hàm này bỏ tiền tố `In_` hoặc `En_` của tên kiểu (không phân biệt hoa thường). Nhờ vậy dùng được cả khi biến khai báo kiểu interface (`In_ShipLine`) lẫn kiểu entity (`En_ShipLine`), đều ra bảng `ShipLine`:

```csharp
QuerySQLServer.GetTableName(typeof(En_DA));                // "DA"
QuerySQLServer.GetTableName(typeof(In_ShipLine));          // "ShipLine"
QuerySQLServer.GetTableName(typeof(Tbl_DA), "Tbl_");       // "DA" (tự chọn tiền tố)
```

`SqlExecute.ExecBulkCopy` cũng dùng chính hàm này khi không truyền tên bảng đích, nên `ExecBulkCopy(list, null)` với `List<En_DA>` sẽ chèn vào bảng `DA`.

#### Property thừa kế khi `T` là interface

`In_ShipLine` kế thừa `In_Base` (`CreateTime`, `IsDelete`). Các hàm `Build*` lấy đủ các property này, nhưng không đưa `IsDelete = false` hay `CreateTime = null` vào câu lệnh nếu người dùng không gán:

```csharp
In_ShipLine filter = new En_ShipLine { ShipNo = "S1" };
string sql = QuerySQLServer.BuildSelect(filter);
// SELECT * FROM [ShipLine] WHERE [ShipNo] = N'S1'
// không có [IsDelete] = 0, vì false là giá trị mặc định của property thừa kế

filter.IsDelete = true;
sql = QuerySQLServer.BuildSelect(filter);
// SELECT * FROM [ShipLine] WHERE [ShipNo] = N'S1' AND [IsDelete] = 1

string update = QuerySQLServer.BuildUpdate(filter, "ShipNo");
// UPDATE [ShipLine] SET [IsDelete] = 1 WHERE [ShipNo] = N'S1'
// khóa chính mặc định (nếu không truyền) cũng là ShipNo, không phải CreateTime
```

Muốn lọc các dòng `IsDelete = 0` khi dùng interface, hãy đổi `IsDelete` thành `bool?` trên `In_Base`, rồi gán `filter.IsDelete = false`. Hoặc gọi với lớp cụ thể: `QuerySQLServer.BuildSelect(new En_ShipLine { ShipNo = "S1", IsDelete = false })`.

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

// Kiểu T có thể là interface, miễn là hàm tạo trả về lớp cụ thể
IList<In_ShipLine?> ships = await db.GetDataReader<In_ShipLine>(
    QuerySQLServer.BuildSelect(shipFilter), () => new En_ShipLine());

// Chạy lệnh không trả dữ liệu (mặc định ExecuteNonQuery, trả về số dòng bị ảnh hưởng)
int rows = (int)await db.ExecuteData(insert);

// Lấy một giá trị đơn (dòng đầu, cột đầu)
object count = await db.ExecuteData("SELECT COUNT(*) FROM [DA]", "ExecuteScalar");
int total = count is DBNull ? 0 : Convert.ToInt32(count);

// Chèn hàng loạt (tên bảng đích để null thì lấy theo tên kiểu, bỏ tiền tố In_ / En_)
await db.ExecBulkCopy(listEntities, "DA");
await db.ExecBulkCopy(listEntities, null);
```

Lưu ý khi thực thi:

- `type` của `ExecuteData` chỉ nhận `"ExecuteNonQuery"` hoặc `"ExecuteScalar"` (không phân biệt hoa thường), giá trị khác sẽ ném `ArgumentException`.
- `ExecuteScalar` trả về `DBNull.Value` (không bao giờ là `null`) khi truy vấn không có dòng nào hoặc giá trị là NULL.
- `GetListData<T>` cần `T` là lớp cụ thể có constructor không tham số. Muốn dùng interface hoặc lớp có constructor đặc biệt thì dùng `GetDataReader` với hàm tạo riêng.
- `ExecBulkCopy` ghép cột theo tên property, nên mọi property public của kiểu phải có cột cùng tên trong bảng đích.
- Mỗi lần gọi mở một kết nối mới rồi đóng ngay. Lỗi SQL (`SqlException`) được ném ra cho nơi gọi xử lý, không bị nuốt.

## Danh sách hàm

### `QuerySQLServer` (static, `using Contellation.Genaral.Connect.SQLServer;`)

| Hàm | Tác dụng |
|---|---|
| `BuildSelect<T>(_whereEntity, _tableName, _columns, _top, _joins, _orderBy, _pageNumber, _pageSize)` | SELECT có TOP, chọn cột, JOIN, WHERE từ entity, ORDER BY, phân trang. |
| `BuildInsert<T>(_entity, _tableName, _outputClause)` | `INSERT ... VALUES` từ các property có giá trị. |
| `BuildInsertSelect<T>(_entity, _sourceTable, _whereEntity, _tableName, _selectColumns, _outputClause)` | `INSERT ... SELECT` từ bảng nguồn. |
| `BuildUpdate<T>(_entity, _primaryKey, _tableName, _outputClause, _nullColumns)` | UPDATE theo khóa chính, hỗ trợ đặt NULL. |
| `BuildUpdate<T>(_entity, _whereEntity, _tableName, _outputClause, _nullColumns)` | UPDATE theo điều kiện từ entity, hỗ trợ đặt NULL. |
| `BuildDelete<T>(entity, primaryKey, tableName, outputClause)` | DELETE theo khóa chính. |
| `BuildDeleteByCondition<T>(_whereEntity, _tableName, _outputClause)` | DELETE theo điều kiện, bắt buộc có điều kiện. |
| `BuildExecute(_spName, _parameters)` | `EXEC` stored procedure, tham số lấy từ property của object. |
| `GetTableName(Type _type, params string[] _prefixes)` | Tên bảng từ tên kiểu, bỏ tiền tố (mặc định `In_`, `En_`). |

### `In_SqlExecute` (lấy qua `connect.SqlExecute`)

| Hàm | Tác dụng |
|---|---|
| `GetDataTableAsync(sql)` | Chạy SQL, trả `DataTable`. |
| `GetDataSetTableAsync(sql)` | Chạy SQL nhiều bảng, trả `DataSet`. |
| `GetDataReader<T>(sql, factory)` | Trả `IList<T?>`, mỗi dòng một object do `factory` tạo. |
| `GetDataReaderSingle<T>(sql, factory)` | Như trên nhưng chỉ lấy dòng đầu, không có thì trả `default`. |
| `GetListData<T>(sql)` | Trả `List<T>`, `T` là lớp cụ thể có constructor không tham số. |
| `ExecuteData(sql, type)` | `ExecuteNonQuery` (số dòng ảnh hưởng) hoặc `ExecuteScalar` (một giá trị đơn). |
| `ExecBulkCopy<T>(list, destinationTableName)` | Chèn hàng loạt bằng `SqlBulkCopy`. |

`SqlExecute` còn có hàm `Field<T>(sql)` (lấy giá trị đầu tiên và đổi sang kiểu `T`) nhưng hàm này không nằm trong `In_SqlExecute`, nên không gọi được qua `connect.SqlExecute`; qua interface hãy dùng `ExecuteData(sql, "ExecuteScalar")`.

## Cách giá trị được đổi thành SQL

| Kiểu .NET | Kết quả trong câu SQL |
|---|---|
| `string`, `char` | `N'...'` (Unicode, dấu `'` được nhân đôi). |
| `bool` | `1` / `0`. |
| `enum` | Số của kiểu nền, ví dụ `1`. |
| `int`, `long`, `decimal`, ... | Số với dấu chấm thập phân, không phân cách hàng nghìn, không phụ thuộc ngôn ngữ máy (không còn lỗi dấu phẩy trên máy Windows tiếng Việt). |
| `float`, `double` | Số theo `InvariantCulture`; `NaN` và vô cực bị từ chối (`ArgumentException`). |
| `DateTime`, `DateTimeOffset` | `'yyyy-MM-ddTHH:mm:ss.fff'` (có mili giây, đúng với mọi cấu hình ngôn ngữ của SQL Server). `DateTimeOffset` chỉ lấy giờ địa phương, không kèm múi giờ. |
| `DateOnly`, `TimeOnly`, `TimeSpan` | `'yyyy-MM-dd'`, `'HH:mm:ss.fffffff'`, `'[d.]hh:mm:ss[.fffffff]'` (ví dụ `'02:30:00'`). |
| `Guid` | `'xxxxxxxx-xxxx-...'` (có nháy đơn). |
| `byte[]` | `0x...` (hex). |
| `null`, `DBNull`, chuỗi rỗng | Bị bỏ qua trong INSERT / UPDATE / WHERE; trong `BuildExecute` thành `NULL`. |

## Lưu ý

- Giá trị được ghép thẳng vào câu SQL (chỉ escape dấu `'` với chuỗi), không dùng tham số. Hãy chỉ dùng cho dữ liệu đáng tin cậy hoặc kiểm tra dữ liệu đầu vào trước khi đưa vào. Tên bảng, `_columns`, `_joins`, `_orderBy`, `_selectColumns`, `_outputClause` cũng được ghép vào nguyên văn.
- Property kiểu không nullable (`int`, `bool`, `DateTime`, ...) luôn có giá trị (0, `false`, `0001-01-01`) nên luôn được đưa vào câu lệnh (cả WHERE lẫn UPDATE). Với cột tùy chọn hãy dùng kiểu nullable như `int?`, `DateTime?`.
- Khóa chính mặc định (khi không truyền `_primaryKey` / `primaryKey`) là property đầu tiên của kiểu, phụ thuộc thứ tự reflection trả về. Nên luôn truyền tên khóa chính cho `BuildUpdate` và `BuildDelete`, nhất là với câu DELETE.
- Nếu `T` là interface (ví dụ `In_ShipLine : In_Base`), `QuerySQLServer` lấy cả property thừa kế từ interface cha (`CreateTime`, `IsDelete`, ...). Property khai báo trên chính `T` đứng trước, nên khóa chính mặc định vẫn là property đầu tiên của `T` (ví dụ `ShipNo`), không phải của interface cha.
- Với property thừa kế từ interface cha, giá trị mặc định của kiểu không nullable (`bool` = `false`, `int` = 0, `DateTime` = `0001-01-01`, `Guid` rỗng, enum = 0, ...) được coi là "chưa gán" và bị bỏ qua trong INSERT / UPDATE / WHERE. Nhờ vậy `BuildSelect` với biến kiểu `In_ShipLine` không tự thêm `WHERE [IsDelete] = 0`. Muốn lọc hoặc gán đúng giá trị mặc định đó, hãy dùng kiểu nullable (`bool? IsDelete`) — khi đó `null` = chưa gán, `false` = gán có chủ đích — hoặc dùng lớp cụ thể (`En_ShipLine`): với lớp, hành vi cũ không đổi, `bool IsDelete = false` vẫn được đưa vào câu lệnh.
- Property khai báo trực tiếp trên interface `T` vẫn theo quy tắc chung: `bool` / `int` không nullable luôn được đưa vào (kể cả `false` / 0).
- Điều quan trọng là kiểu `T` lúc gọi, không phải kiểu runtime của object: `BuildSelect(filter)` khi `filter` khai báo là `In_ShipLine` sẽ bỏ qua `IsDelete = false`, còn `BuildSelect(new En_ShipLine { ShipNo = "S1" })` thì `T` là lớp nên vẫn có `WHERE [IsDelete] = 0`.
- Khi đọc dữ liệu bằng `GetDataReader`, property được gán theo lớp cụ thể do `factory` tạo ra nên đủ cả property của lớp cha.
- `BuildInsertSelect`: `_selectColumns` được dùng nguyên văn (cho phép biểu thức như `GETDATE()`), số lượng phải bằng số cột đích; tự bọc `[ ]` nếu tên cột có khoảng trắng.
- `BuildSelect`: mục trong `_columns` được tự bọc `[ ]` (mục là `*` hoặc bắt đầu bằng `[` được giữ nguyên, ví dụ `"[Status] AS S"`).
- Cột kiểu `datetime` của SQL Server chỉ chính xác đến khoảng 3 mili giây; giá trị `DateTime.MinValue` nằm ngoài phạm vi của `datetime`.
- Lưu `StringConnect` có mật khẩu trong mã nguồn hoặc repo công khai là không an toàn, hãy lấy từ cấu hình hoặc biến môi trường.
