# Contellation.Genaral.Servers

Thư viện kết nối **SQL Server thuần .NET (0 thư viện ngoài)** trong `Contellation.Genaral`, cài đặt trực tiếp giao thức **MS-TDS 7.4** trên `TcpClient` + `SslStream` của .NET BCL.

## Kiến trúc

| Thư mục / Tệp | Vai trò |
|---|---|
| `Connect.cs` | Lớp `Connect` (cài đặt `In_Connect`): tạo chuỗi kết nối an toàn (tự thoát ký tự `;`, `"`, `'`) và khởi tạo `SqlExecute`. |
| `SQLServer/SqlExecute.cs` | Lớp `SqlExecute` (cài đặt `In_SqlExecute`): chạy truy vấn bất đồng bộ, truy vấn tham số hóa, ánh xạ object, `ExecBulkCopy` và giao dịch. |
| `SQLServer/QuerySQLServer.cs` | Bộ sinh câu SQL theo entity (giữ nguyên tương thích cũ). |
| `SQLServer/QuerySQLServer.Parameterized.cs` | Bộ sinh câu SQL **tham số hóa** (`QuerySQLServerParameterized`) chống SQL Injection 100%. |
| `Tds/SqlServerOptions.cs` | Cấu hình có kiểu mạnh và bộ phân tích chuỗi kết nối (`ToString()` tự ẩn mật khẩu). |
| `Tds/TdsProtocol.cs` & `TdsPacketIO.cs` | Khung gói tin MS-TDS 7.4 (PRELOGIN, đường hầm TLS 1.2, LOGIN7, SQL Browser UDP 1434, Attention hủy lệnh, giới hạn `MaxResponseBytes`). |
| `Tds/TdsTypeSystem.cs` & `TdsTokenParser.cs` | Giải mã đầy đủ kiểu dữ liệu SQL Server (kể cả `NVARCHAR(MAX)`/PLP, `NBCROW`, `DECIMAL`, `DATETIME2`, `DATETIMEOFFSET`, `GUID`) và mã hóa RPC `sp_executesql`. |
| `Tds/SqlServerConnection.cs` | Phiên kết nối TCP + TLS an toàn đa luồng (`IAsyncDisposable`), theo dõi `TransactionDescriptor`. |
| `Tds/SqlServerConnectionPool.cs` | Bộ tái sử dụng kết nối theo từng chuỗi kết nối (`MaxPoolSize`, tự thu hồi kết nối rảnh/hỏng, gửi cờ `RESETCONNECTION`). |
| `Tds/SqlServerTransaction.cs` | Quản lý giao dịch `CommitAsync` / `RollbackAsync` (tự Rollback khi `DisposeAsync` nếu chưa Commit). |
| `Tds/SqlServerException.cs` & `SqlServerError.cs` | Ngoại lệ có kiểu (`Number`, `Severity`, `State`, `LineNumber`, `IsTransient`). |

## Bảo mật mặc định

1. **Mã hóa TLS 1.2 bắt buộc (`Encrypt=True`)**: Từ chối kết nối nếu máy chủ cố hạ cấp (`ENCRYPT_NOT_SUP` / `ENCRYPT_OFF`).
2. **Xác thực chứng chỉ X.509 (`TrustServerCertificate=False`)**: Không âm thầm bỏ qua chứng chỉ tự ký. Với máy chủ LAN dùng chứng chỉ tự ký, nên ghim dấu vân tay SHA-256 bằng `CertificateThumbprint` (so sánh thời gian hằng) thay vì bật `TrustServerCertificate=True`.
3. **Chống SQL Injection**: Toàn bộ truy vấn có tham số được gửi qua gói **RPC `sp_executesql`** (`0x03`), không ghép chuỗi. Dùng `QuerySQLServerParameterized` khi sinh câu lệnh từ entity.
4. **Không lộ mật khẩu**: `SqlServerOptions.ToString()` luôn che mật khẩu thành `***`, khóa pool băm mật khẩu bằng SHA-256, và bộ đệm mật khẩu trong `LOGIN7` được xóa bằng `CryptographicOperations.ZeroMemory`.
5. **Chống tràn bộ nhớ & treo kết nối**: Giới hạn `MaxResponseBytes` (mặc định 64 MB), `ConnectTimeoutSeconds` (15s), `CommandTimeoutSeconds` (30s) và tự gửi gói `Attention (0x06)` khi hủy qua `CancellationToken`.

## Ví dụ sử dụng

### 1. Kết nối bằng `SqlServerOptions` (khuyến nghị)

```csharp
using Contellation.Genaral.Servers;
using Contellation.Genaral.Servers.Tds;

var connect = new Connect();
var db = connect.ConnectSqlServer(new SqlServerOptions
{
    Host = "192.168.1.10",
    Port = 1433,
    Database = "ContellationDb",
    UserId = "app_user",
    Password = "StrongPassword!123",
    Encrypt = SqlEncryptMode.Mandatory,
    // Khuyến nghị cho chứng chỉ tự ký LAN: ghim SHA-256 thay vì TrustServerCertificate = true
    CertificateThumbprint = "AB12CD34..." // 64 ký tự hex SHA-256 (hoặc bỏ trống nếu dùng chứng chỉ CA hợp lệ)
});

bool ok = await db.TestConnectionAsync();
```

### 2. Truy vấn có tham số (chống SQL Injection)

```csharp
// Dùng object vô danh làm tham số
DataTable dt = await db.GetDataTableAsync(
    "SELECT [Id], [Name], [Amount] FROM [Orders] WHERE [Status] = @Status AND [Customer] = @Customer",
    new { Status = 1, Customer = userInput },
    cancellationToken);

// Ánh xạ sang danh sách object
var orders = await db.GetDataReaderAsync(
    "SELECT [Id], [Name] FROM [Orders] WHERE [Status] = @Status",
    () => new Order(),
    new { Status = 1 },
    cancellationToken);

// Hoặc sinh tự động từ entity với QuerySQLServerParameterized
var q = QuerySQLServerParameterized.BuildInsert(new Order { Name = "Đơn mới", Amount = 250_000m });
int rows = await db.ExecuteNonQueryAsync(q.Sql, q.Parameters, cancellationToken);
```

### 3. Giao dịch (Transaction) & Ghi hàng loạt (`ExecBulkCopy`)

```csharp
var sql = (SqlExecute)db;
await sql.ExecuteInTransactionAsync(async tx =>
{
    await tx.ExecuteNonQueryAsync("UPDATE [Accounts] SET [Balance] = [Balance] - @Amt WHERE [Id] = @FromId",
        new { Amt = 100m, FromId = 1 });
    await tx.ExecuteNonQueryAsync("UPDATE [Accounts] SET [Balance] = [Balance] + @Amt WHERE [Id] = @ToId",
        new { Amt = 100m, ToId = 2 });
});

// Ghi hàng loạt an toàn (tự chia lô tham số hóa trong một giao dịch)
await db.ExecBulkCopy(orderList, "Orders");
```

## Lưu ý về Windows Authentication (`Trusted_Connection=True`)

Trình điều khiển TDS 7.4 thuần .NET này không phụ thuộc thư viện ngoài hay DLL bản địa (`SNI.dll`), nên hiện hỗ trợ **SQL Authentication (User ID + Password qua TLS 1.2)** chạy đồng nhất trên Windows, Linux và macOS. Nếu truyền `Trusted_Connection=True`, thư viện sẽ ném `NotSupportedException` kèm hướng dẫn rõ ràng thay vì âm thầm thất bại.
