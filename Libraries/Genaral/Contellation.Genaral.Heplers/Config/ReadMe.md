# Config (Helpers)

## Tổng quan

Đọc/ghi file cấu hình XML của `Contellation.Genaral` (`XML` / `In_XML`).

| Thành phần | Vị trí |
|---|---|
| Lớp xử lý | `XML.cs` — namespace `Contellation.Genaral.Heplers` |
| Interface | `../../Contellation.General.Interfaces/Config/In_XML.cs` |

Hỗ trợ hai kiểu lưu:

- Khóa/giá trị: `<Setting Key="..." Value="..." />`
- Phần tử/đối tượng: attribute + phần tử con (`AddAs` / `GetAs`)

## Tính năng chính

- Không giữ cache: mỗi lần đọc/ghi đụng đĩa ngay.
- Tự dựng đường dẫn từ `ApplicationOwner` / `ApplicationName` / `ApplicationVersionName`.
- Hỗ trợ đường dẫn tệp tường minh qua constructor.

## Cài đặt / Nhúng Shared Project

```xml
<UseContellationHelpers>true</UseContellationHelpers>
```

## Ví dụ sử dụng

```csharp
var cfg = new XML();
cfg.ApplicationName = "Contellation";
cfg.SetValue("Theme", "Dark");
string? theme = cfg.GetValue("Theme");
```

## Lưu ý

- Blazor WebAssembly không có hệ thống file máy tính như desktop; không dùng lớp này để lưu cấu hình trên trình duyệt.
- Một số tham số API cũ còn tiền tố `_`; chuẩn mới là camelCase ([CODING_CONVENTIONS.md](../../CODING_CONVENTIONS.md)).
