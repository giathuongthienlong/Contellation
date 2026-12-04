# Contellation.Genaral

`Contellation.Genaral` là thư viện dùng chung của repo Contellation. Các project khác (DTO, DAL, BLL, API, WPF) tham chiếu project này để dùng lại phần kết nối HTTP, SQL Server, mã QR, cấu hình XML và các interface dùng chung.

Mã nguồn được tách thành các **shared project** (`.shproj` / `.projitems`) và được gom vào một assembly khi build `Contellation.Genaral.csproj`.

## Nền tảng và phụ thuộc

| Mục | Giá trị |
|---|---|
| Target framework | `net6.0` |
| Ngôn ngữ | C# 12, nullable, implicit usings |
| Gói NuGet | `Microsoft.Extensions.DependencyInjection` 6.0.2, `System.Data.SqlClient` 4.9.1, `System.Configuration.ConfigurationManager` 11.0.0 |

`System.Configuration.ConfigurationManager` vẫn còn trong file project, nhưng mã nguồn hiện không còn gọi `ConfigurationManager` sau khi phần đọc App.config được bỏ khỏi Config XML.

## Các shared project

| Shared project | Nội dung |
|---|---|
| [Interfaces](../Contellation.General.Interfaces/) | Interface tiền tố `In_`: `In_XML`, `In_HttpConnect`, `In_Connect`, `In_SqlExecute`, `In_QRCode`. |
| [Extensions](../Contellation.General.Extensions/) | `OnChanged` (`INotifyPropertyChanged`) và các extension phục vụ QRCoder. |
| [Converters](../Contellation.General.Converters/) | Chuyển thuộc tính của lớp thành mảng chuỗi, và chuyển giữa danh sách đối tượng với `DataTable`. |
| [Heplers / Config](../Contellation.Genaral.Heplers/Config/ReadMe.md) | Đọc và ghi file cấu hình XML (`XML` / `In_XML`), gồm cài đặt dạng khóa/giá trị. |
| [Enums](../Contellation.Genaral.Enums/) | Enum dùng chung: `E_Api` (HTTP) và các enum của QRCoder. |
| [Https](../Contellation.Genaral.Https/ReadMe.md) | `HttpConnect` / `In_HttpConnect`: gọi HTTP (GET, POST, PUT, PATCH, DELETE, QUERY), JSON, bearer token. |
| [Servers / SQLServer](../Contellation.Genaral.Servers/SQLServer/ReadMe.md) | `Connect` dựng chuỗi kết nối SQL Server; `SqlExecute` chạy lệnh SQL; `QuerySQLServer` dựng câu SQL từ kiểu dữ liệu. |
| [QRCoder](../Contellation.Genaral.QRCoder/ReadMe.md) | Tạo mã QR. `QRCodeHelper` / `In_QRCode` tạo PNG, Base64, data URI và SVG mà không cần GDI+. |
| [Structs](../Contellation.Genaral.Structs/) | Struct nội bộ của bộ sinh mã QR (phiên bản, mẫu căn chỉnh, đa thức, ...). |
| [Exceptions](../Contellation.General.Exceptions/) | Exception của các payload QR (Swiss QR, Girocode, ShadowSocks, ...). |

## Tham chiếu và DI

Tham chiếu project:

```xml
<ProjectReference Include="..\..\Libraries\Genaral\Contellation.Genaral\Contellation.Genaral.csproj" />
```

Đăng ký dịch vụ bằng `GeneralService.ConfigureServices`:

```csharp
using Contellation.Genaral;

builder.Services.ConfigureServices();
```

Hiện đăng ký singleton:

| Interface | Cài đặt |
|---|---|
| `In_Connect` | `Connect` |
| `In_HttpConnect` | `HttpConnect` |
| `In_QRCode` | `QRCodeService` |
| `In_XML` | `XML` (file mặc định `properties.cfg` trong ApplicationData theo Owner/Name/Version; xem [Config](../Contellation.Genaral.Heplers/Config/ReadMe.md)) |

## Trạng thái

### Đã có

- Gom các shared project ở bảng trên vào `Contellation.Genaral`.
- HTTP: `HttpConnect` với các phương thức GET, POST, PUT, PATCH, DELETE, QUERY.
- SQL Server: chuỗi kết nối, thực thi lệnh, dựng câu SQL.
- QR: `QRCodeHelper` tạo PNG, Base64, data URI, SVG không dùng GDI+.
- Config XML: API element/đối tượng cũ, thêm đọc/ghi khóa-giá trị có kiểu (`GetValue`, `TryGetValue`, `SetValue`, `DeleteValue`), constructor nhận đường dẫn file, đường dẫn mặc định theo Owner/Name/Version (có chuyển tiếp từ file cũ), `UpdateAs` gộp và giữ dữ liệu lồng nhau, đọc XML cấm DTD, ghi qua file tạm.
- DI qua `GeneralService` cho `In_Connect`, `In_HttpConnect`, `In_QRCode`, `In_XML`.
- ReadMe riêng: [Https](../Contellation.Genaral.Https/ReadMe.md), [SQL Server](../Contellation.Genaral.Servers/SQLServer/ReadMe.md), [QRCoder](../Contellation.Genaral.QRCoder/ReadMe.md), [Config](../Contellation.Genaral.Heplers/Config/ReadMe.md).

### Đang làm / còn hạn chế đã thấy

- `Connect.StringConnectSqlServer` đọc `_stringConnect[0]` trước khi kiểm tra mảng rỗng, nên mảng rỗng gây `IndexOutOfRangeException`.
- `HttpConnect` nằm chung assembly với `System.Data.SqlClient`. Blazor WASM không dùng được SqlClient, nên chưa dùng HTTP trên WASM cho đến khi tách project HTTP ra riêng (điểm đã hoãn).
- Cảnh báo nullable trong `Extensions/Inputs/OnChanged.cs`.
- File solution `Contellation.slnx` cần SDK mới hơn SDK 8 đang dùng để build; build từng `.csproj` thì được.
- Nhánh `refactor/customControls` vẫn trỏ cùng commit với `main`, chưa gộp vào `refactor/Genaral`.

### Đề xuất sau này

Các mục dưới đây là **đề xuất**, chưa làm:

- Sửa `Connect.StringConnectSqlServer` để kiểm tra mảng null hoặc rỗng trước khi đọc `_stringConnect[0]`.
- Tách phần HTTP thành project riêng để Blazor WASM dùng được mà không kéo `System.Data.SqlClient`.
- Chuyển `System.Data.SqlClient` sang `Microsoft.Data.SqlClient`.
- Nâng target khỏi `net6.0` (đã hết hỗ trợ).
- Sửa cảnh báo nullable trong `OnChanged.cs`.
- Dùng SDK hỗ trợ định dạng `.slnx`, hoặc giữ file solution cũ nếu cần build cả solution bằng SDK 8.
- Các bộ vẽ QR dùng `Bitmap` (`QRCode`, `ArtQRCode`) đang tắt sau `#if SYSTEM_DRAWING`. Đề xuất giữ như vậy nếu không cần GDI+, hoặc bật lại khi có nhu cầu trên Windows.
- Xem lại gói `System.Configuration.ConfigurationManager` nếu không còn dùng.
- Tiếp tục nhánh `refactor/customControls` khi được yêu cầu.
