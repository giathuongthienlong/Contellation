# SQLServer

## Tổng quan

Phần thực thi SQL trong `Contellation.Genaral.Servers`: dựng connection string, sinh câu lệnh từ entity và chạy truy vấn bất đồng bộ qua trình điều khiển TDS thuần BCL.

| Thành phần | File | Vai trò |
|---|---|---|
| Chuỗi kết nối | `../Connect.cs` | Windows Auth / SQL Auth, `TrustServerCertificate` |
| Sinh SQL | `QuerySQLServer.cs`, `QuerySQLServer.Parameterized.cs` | Entity → SQL (ưu tiên bản tham số hóa) |
| Thực thi | `SqlExecute.cs` | `In_SqlExecute`: DataTable/DataSet/object/scalar, giao dịch |

## Tính năng chính

- Windows Authentication và SQL Authentication.
- Truy vấn tham số hóa chống SQL Injection.
- `TestConnectionWithDetailsAsync` trả giai đoạn bắt tay / Trace lỗi.
- Pool kết nối, hủy lệnh bằng Attention packet.

## Cài đặt / Nhúng Shared Project

Thuộc `UseContellationServers` (xem [../ReadMe.md](../ReadMe.md)).

## Ví dụ sử dụng

```csharp
In_SqlExecute sql = connect.SqlExecute!;
DataTable table = await sql.ExecuteDataTableAsync("SELECT TOP 10 * FROM dbo.Items WHERE Code = @code", new { code = "A01" });
```

## Lưu ý

- Interface `In_SqlExecute` nằm ở `Contellation.General.Interfaces/Server`.
- Máy chủ SQL Server 2008 R2 RTM (`10.50.1600`) có thể cần SP2+ khi buộc mã hóa TLS 1.0 (KB2653857).
