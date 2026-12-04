# Config

Thư mục này chứa lớp đọc và ghi file cấu hình XML của `Contellation.Genaral`.

| Thành phần | Vị trí | Vai trò |
|---|---|---|
| Lớp xử lý | `Config/XML.cs` | Đọc, ghi element và cài đặt dạng khóa/giá trị trong file XML. |
| Interface | `../Contellation.General.Interfaces/Config/In_XML.cs` | `In_XML`: cùng các hàm với `XML`, dùng khi tiêm qua DI. |

## File mặc định

`new XML()` lưu file `properties.cfg` trong thư mục ApplicationData của người dùng:

- Windows: `%AppData%\properties.cfg`
- Linux: `~/.config/properties.cfg`
- macOS: thư mục Application Support của người dùng

Constructor chạy trước khi người gọi gán được `ApplicationOwner`, `ApplicationName`, `ApplicationVersionName`, nên đường dẫn mặc định thực tế là thư mục ApplicationData cộng `properties.cfg`. Gán các thuộc tính đó sau khi tạo đối tượng không đổi `FileName`. Muốn chọn file khác thì truyền đường dẫn vào constructor.

```csharp
// File tùy chọn. Đường dẫn tương đối tính từ thư mục chạy ứng dụng.
var config = new XML("config/app.xml");

// Đường dẫn tuyệt đối giữ nguyên
var configAbs = new XML("/var/app/settings.xml");
```

Đường dẫn thực tế nằm ở `config.FileName`.

Trên Blazor WebAssembly không có hệ thống file như máy tính. Lớp này không lưu cấu hình trên trình duyệt.

## Cài đặt dạng khóa / giá trị

Dùng khi chỉ cần lưu một giá trị theo tên. Mỗi cài đặt là một element:

```xml
<?xml version="1.0" encoding="utf-8"?>
<Configuration>
  <Setting Key="Theme" Value="Dark" />
  <Setting Key="FontSize" Value="14" />
</Configuration>
```

```csharp
using Contellation.Genaral.Heplers;

var config = new XML("config/app.xml");

config.SetValue("Theme", "Dark");
config.SetValue("FontSize", 14);

string theme = config.GetValue("Theme", "Light");
int fontSize = config.GetValue("FontSize", 12);

if (config.TryGetValue<int>("FontSize", out var size))
{
    // size là 14
}

config.DeleteValue("Theme");
```

- File chưa có hoặc rỗng: đọc trả về `null` hoặc giá trị mặc định, không ném lỗi. Ghi sẽ tạo file.
- Số thập phân được ghi và đọc theo văn hóa bất biến (dấu chấm), để file dùng được trên mọi máy.
- Mỗi lần ghi lưu ngay xuống đĩa. Mỗi lần đọc lấy nội dung mới nhất trên đĩa, không giữ bộ nhớ đệm.
- `Reload()` chỉ kiểm tra file có tồn tại và đọc được hay không.

## Đọc và ghi element

API cũ vẫn giữ nguyên: `GetElements`, `GetElement`, `GetChildElements`, `GetAttribute`, `AddElement`, `UpdateAttribute`, `DeleteElement`, `GetAllAs`, `GetAs`, `AddAs`, `UpdateAs`, `DeleteAs`.

Khi tên element để trống (`""`), các hàm `GetAllAs`, `GetAs`, `AddAs`, `UpdateAs`, `DeleteAs` dùng tên của kiểu dữ liệu.

## An toàn

- Đọc XML cấm DTD và không phân giải thực thể ngoài (chống XXE).
- Ghi ra file tạm cùng thư mục rồi thay thế file đích, tránh file dở dang nếu quá trình ghi bị ngắt.
- Các thao tác trên cùng một đường dẫn file được khóa trong cùng một tiến trình. Không khóa giữa nhiều tiến trình.

## DI

`GeneralService.ConfigureServices` đăng ký `In_XML` với `XML` (singleton, file mặc định).

```csharp
using Contellation.Genaral;
using Contellation.General.Interfaces.Config;

builder.Services.ConfigureServices();

// Trong lớp dùng cấu hình
public class Sample
{
    private readonly In_XML _config;

    public Sample(In_XML config)
    {
        _config = config;
    }
}
```

Nếu cần file khác file mặc định, tạo `new XML("đường/dẫn.xml")` trực tiếp thay vì lấy từ DI.
