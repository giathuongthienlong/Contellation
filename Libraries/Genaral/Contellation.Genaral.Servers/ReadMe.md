# Contellation.Genaral.Servers

## Tổng quan

Shared Project kết nối **SQL Server thuần .NET** (0 thư viện SQL ngoài) bằng giao thức **MS-TDS 7.4** trên `TcpClient` + `SslStream`.

## Tính năng chính

| Thành phần | Vai trò |
|---|---|
| `Connect.cs` | Tạo chuỗi kết nối / `SqlExecute` (`In_Connect`) |
| `SQLServer/SqlExecute.cs` | Thực thi batch/RPC, tham số hóa, giao dịch |
| `SQLServer/QuerySQLServer*.cs` | Sinh SQL từ entity (có bản tham số hóa) |
| `Tds/*` | PRELOGIN, TLS, LOGIN7, token parser, pool |

- SQL Auth và Windows Auth (SSPI trên Windows).
- `TrustServerCertificate`, `AllowLegacyTls`, ghim `CertificateThumbprint`.
- Cảnh báo rõ khi SQL Server 2008/2008 R2 cũ gặp lỗi TLS tách bản ghi (KB2653857).

## Cài đặt / Nhúng Shared Project

```xml
<UseContellationServers>true</UseContellationServers>
```

Hồ sơ `Mobile` mặc định **tắt** Servers.

## Ví dụ sử dụng

```csharp
var connect = new Connect();
In_SqlExecute sql = connect.ConnectSqlServer(
    "Server=host,1433;Database=App;User ID=sa;Password=***;Encrypt=True;TrustServerCertificate=True;AllowLegacyTls=True");
var (ok, err) = await sql.TestConnectionWithDetailsAsync();
```

## Lưu ý

- Không còn phụ thuộc `System.Data.SqlClient`.
- Chi tiết API SQL: [SQLServer/ReadMe.md](SQLServer/ReadMe.md).
- Quy ước: [CODING_CONVENTIONS.md](../CODING_CONVENTIONS.md).
