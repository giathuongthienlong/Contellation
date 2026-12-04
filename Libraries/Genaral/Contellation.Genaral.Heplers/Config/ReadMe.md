# Config

Thư mục này chứa lớp đọc và ghi file cấu hình XML của `Contellation.Genaral`.

| Thành phần | Vị trí | Vai trò |
|---|---|---|
| Lớp xử lý | `Config/XML.cs`, namespace `Contellation.Genaral.Heplers` | Đọc, ghi phần tử XML và cài đặt dạng khóa/giá trị. |
| Interface | `../Contellation.General.Interfaces/Config/In_XML.cs`, namespace `Contellation.General.Interfaces.Config` | `In_XML`: cùng các thuộc tính và hàm công khai với `XML` (trừ constructor), dùng khi tiêm qua DI. |

Hai kiểu dữ liệu có thể nằm chung một file:

- **Khóa / giá trị:** mỗi cài đặt là `<Setting Key="..." Value="..." />`, dùng `GetValue` / `SetValue` / `TryGetValue` / `DeleteValue`.
- **Phần tử / đối tượng:** phần tử có thuộc tính (attribute) và phần tử con, dùng `AddElement` / `GetElement` hoặc `AddAs` / `GetAs` / `GetAllAs`.

Tham số công khai có tiền tố `_`. Khi truyền theo tên phải viết đúng, ví dụ `_key:`, `_defaultValue:`, `_elementName:`.

Lớp này **không giữ bộ nhớ đệm**. Mỗi lần đọc lấy nội dung mới nhất trên đĩa. Mỗi lần ghi lưu ngay xuống đĩa. Không có hàm `Save()` công khai riêng.

Trên Blazor WebAssembly không có hệ thống file như máy tính. Lớp này không lưu cấu hình trên trình duyệt.

## Vị trí file

### `new XML()` — đường dẫn mặc định

`FileName` và `PropertiesDirectory` được **tính khi đọc**, từ giá trị hiện tại của các thuộc tính (không phải chỉ lúc gọi constructor):

```text
ApplicationData / ApplicationOwner / ApplicationName / ApplicationVersionName / NameFile
```

`NameFile` mặc định là `properties.cfg`. Các đoạn `ApplicationOwner`, `ApplicationName`, `ApplicationVersionName` **rỗng bị bỏ**, nên đường dẫn không chứa thư mục trống.

Constructor không tham số điền sẵn các thuộc tính đó từ **assembly khởi động** (`Assembly.GetEntryAssembly()`, không có thì assembly đang chạy), nếu thuộc tính còn rỗng:

| Thuộc tính | Nguồn (theo thứ tự, bỏ giá trị rỗng) |
|---|---|
| `ApplicationOwner` | `AssemblyCompany`, nếu không có thì `AssemblyProduct` |
| `ApplicationName` | `AssemblyProduct`, nếu không có thì tên assembly |
| `ApplicationVersionName` | `AssemblyInformationalVersion` (bỏ phần sau dấu `+`), nếu không có thì `FileVersion`, rồi phiên bản assembly |
| `ApplicationVersionNumber` | `FileVersion` của assembly (chỉ mang thông tin, không nằm trong đường dẫn) |

Ví dụ: company `CongTy`, product `Contellation`, version `1.0.0` thì file mặc định là:

| Hệ điều hành | Thư mục gốc (`ApplicationData`) | Ví dụ `FileName` |
|---|---|---|
| Windows | `%AppData%` (thường là `C:\Users\<tên>\AppData\Roaming`) | `%AppData%\CongTy\Contellation\1.0.0\properties.cfg` |
| Linux | `~/.config` | `~/.config/CongTy/Contellation/1.0.0/properties.cfg` |
| macOS | `~/Library/Application Support` | `~/Library/Application Support/CongTy/Contellation/1.0.0/properties.cfg` |

Nếu không đọc được company/product/version, các đoạn đó để trống và file nằm trực tiếp trong ApplicationData (`.../properties.cfg`) — giống vị trí cũ.

**Gán `ApplicationOwner`, `ApplicationName`, `ApplicationVersionName` hoặc `NameFile` sau `new XML()` sẽ đổi nơi đọc/ghi** (vì đường dẫn được tính lại). Gán tường minh `FileName` hoặc `PropertiesDirectory` thì giá trị đó được giữ; lúc ấy đổi Owner/Name/Version không còn đổi `FileName` (nếu đã gán `FileName`) hoặc thư mục (nếu đã gán `PropertiesDirectory`).

```csharp
var config = new XML();
config.ApplicationOwner = "CongTy";
config.ApplicationName = "Contellation";
config.ApplicationVersionName = "1.0";
// FileName lúc này là .../CongTy/Contellation/1.0/properties.cfg
```

Thư mục và file **chỉ được tạo khi có thao tác ghi**. Đường dẫn dự kiến luôn nằm ở `config.FileName`.

#### Chuyển từ file cũ

Trước đây, vì các đoạn tên còn rỗng lúc tạo đối tượng, file mặc định nằm trực tiếp trong ApplicationData (`%AppData%\properties.cfg`, `~/.config/properties.cfg`, ...).

Hành vi chuyển tiếp:

- Nếu file **mới** (theo Owner/Name/Version) đã có, đọc và ghi file đó.
- Nếu file mới **chưa có** nhưng file **cũ** còn, lần đọc dùng file cũ. Lần ghi đầu tiên lưu toàn bộ nội dung (kèm thay đổi) sang đường dẫn mới. File cũ **không bị xóa**.
- Constructor `XML(string)` và trường hợp đã gán tường minh `FileName` / `PropertiesDirectory` không dùng quy tắc này.

### `new XML(string _filePath)` — đường dẫn chỉ định

- Đường dẫn rỗng hoặc chỉ khoảng trắng: ném `ArgumentException` ("Đường dẫn file cấu hình không được rỗng.", tham số `_filePath`).
- Đường dẫn tuyệt đối: được chuẩn hóa bằng `Path.GetFullPath`.
- Đường dẫn tương đối: tính từ thư mục chạy ứng dụng (`AppContext.BaseDirectory`), không phải thư mục làm việc hiện tại.
- Constructor tạo thư mục chứa file nếu chưa có, nhưng **chưa tạo file**. File chỉ xuất hiện khi có thao tác ghi (`SetValue`, `AddElement`, `AddAs`, ...).
- Constructor vẫn điền Owner / Name / Version từ assembly như `new XML()`, nhưng `FileName` là đường dẫn đã chỉ định và **không đổi** khi gán lại các thuộc tính đó. `PropertiesDirectory` vẫn là thư mục mặc định tính từ các thuộc tính (không nhất thiết trùng thư mục của `FileName`).

```csharp
// Tương đối: <thư mục chạy ứng dụng>/config/app.xml
var config = new XML("config/app.xml");

// Tuyệt đối (Windows / Linux)
var configAbs = new XML(@"C:\App\settings.xml");
var configLinux = new XML("/var/app/settings.xml");
```

## Định dạng file XML

File do lớp này ghi ra luôn có khai báo UTF-8 (không BOM), gốc mặc định là `Configuration`, và được thụt dòng.

### Kiểu khóa / giá trị

```xml
<?xml version="1.0" encoding="utf-8"?>
<Configuration>
  <Setting Key="Theme" Value="Dark" />
  <Setting Key="FontSize" Value="14" />
  <Setting Key="Ratio" Value="1.5" />
</Configuration>
```

Khóa được so khớp phân biệt hoa thường (`StringComparison.Ordinal`). Các `<Setting>` phải là **con trực tiếp** của phần tử gốc.

### Kiểu phần tử / thuộc tính, kể cả đối tượng lồng nhau

```xml
<?xml version="1.0" encoding="utf-8"?>
<Configuration>
  <Window Id="Main" Width="1280" Height="720">
    <Control Id="Ok" Text="Đồng ý" />
  </Window>
  <Contact Id="c1" Name="An" Age="30">
    <Home City="Hà Nội" Street="Láng" />
    <Tags>
      <String>vip</String>
      <String>hn</String>
    </Tags>
    <Phones>
      <Phone Number="0901" />
    </Phones>
  </Contact>
</Configuration>
```

Với `AddAs` / `GetAs`: thuộc tính đơn giản của lớp thành attribute; đối tượng con thành phần tử cùng tên thuộc tính; `List<T>` thành một phần tử bao, trong đó phần tử đơn giản lấy tên kiểu .NET (`String`, `Int32`, ...), phần tử phức tạp lấy tên lớp.

Hai kiểu trên có thể nằm chung một file. `GetValue` chỉ tìm `<Setting>`, không đọc các phần tử khác.

## Đăng ký DI và tiêm `In_XML`

`GeneralService.ConfigureServices` đăng ký singleton `In_XML` → `XML` bằng constructor không tham số (file mặc định theo Owner / Name / Version trong ApplicationData):

```csharp
using Contellation.Genaral;
using Contellation.Genaral.Heplers;
using Contellation.General.Interfaces.Config;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.ConfigureServices();
using var provider = services.BuildServiceProvider();

In_XML config = provider.GetRequiredService<In_XML>();
// config.FileName là file mặc định, ví dụ ~/.config/<Owner>/<Name>/<Version>/properties.cfg
```

Trong ứng dụng ASP.NET / WPF đã gọi `builder.Services.ConfigureServices()` hoặc tương đương:

```csharp
public class Sample
{
    private readonly In_XML _config;

    public Sample(In_XML config)
    {
        _config = config;
    }
}
```

Nếu cần file khác file mặc định, tạo `new XML("đường/dẫn.xml")` rồi đăng ký bằng tay, hoặc gán `FileName` sau khi lấy đối tượng từ DI. Đừng ghi đè file mặc định nếu nhiều thành phần cùng dùng singleton đó.

## Tham chiếu từng thành viên

### Constructor

#### `XML()`

```csharp
public XML()
```

Tạo đối tượng với file mặc định như mục [Vị trí file](#vị-trí-file). Điền Owner / Name / Version từ assembly khởi động nếu có. Không tạo thư mục hay file cho đến khi có thao tác ghi.

Không ném lỗi khi file chưa tồn tại.

```csharp
var config = new XML();
string path = config.FileName;
```

#### `XML(string _filePath)`

```csharp
public XML(string _filePath)
```

| Tham số | Kiểu | Mặc định | Ý nghĩa |
|---|---|---|---|
| `_filePath` | `string` | (bắt buộc) | Đường dẫn file. Tương đối tính từ `AppContext.BaseDirectory`. |

**Ngoại lệ:** `ArgumentException` nếu `_filePath` null, rỗng hoặc chỉ khoảng trắng.

```csharp
var config = new XML("config/app.xml");
```

Constructor chỉ có trên lớp `XML`, không có trên `In_XML`.

### Thuộc tính

Tất cả đều là `string`, có `get` và `set`. Với constructor mặc định, `PropertiesDirectory` và `FileName` được tính từ các thuộc tính đường dẫn hiện tại, trừ khi đã gán tường minh.

| Thuộc tính | Mặc định sau `new XML()` | Ý nghĩa |
|---|---|---|
| `NameFile` | `"properties.cfg"` | Tên file trong đường dẫn mặc định. Gán sau sẽ đổi `FileName` (nếu chưa gán tường minh `FileName`). |
| `RootName` | `"Configuration"` | Tên phần tử gốc khi tạo file mới. Khi đọc: tìm phần tử tên này, không có thì dùng gốc thực tế của file. |
| `ApplicationName` | Tên product/assembly nếu có, không thì `""` | Đoạn tên ứng dụng trong đường dẫn mặc định. Gán sau sẽ đổi đường dẫn mặc định. |
| `ApplicationOwner` | Company hoặc product nếu có, không thì `""` | Đoạn chủ sở hữu trong đường dẫn mặc định. Gán sau sẽ đổi đường dẫn mặc định. |
| `ApplicationVersionName` | InformationalVersion / FileVersion nếu có, không thì `""` | Đoạn phiên bản trong đường dẫn mặc định. Gán sau sẽ đổi đường dẫn mặc định. |
| `ApplicationVersionNumber` | `FileVersion` nếu đọc được, không thì `""` | Chỉ mang thông tin, không tham gia đường dẫn. |
| `PropertiesDirectory` | ApplicationData + Owner/Name/Version (bỏ đoạn rỗng) | Thư mục mặc định, tính khi đọc. Gán tường minh thì không còn tính từ Owner/Name/Version. |
| `FileName` | `PropertiesDirectory` + `NameFile` | Đường dẫn file đang dùng. Gán tường minh (hoặc dùng `XML(string)`) thì không còn tính lại. |

```csharp
var config = new XML("config/app.xml");
Console.WriteLine(config.FileName);
config.RootName = "Configuration";
```

### API khóa / giá trị

Các hàm này chỉ làm việc với phần tử `<Setting Key="..." Value="..." />` là con trực tiếp của gốc.

#### `GetValue(string _key)`

```csharp
string? GetValue(string _key)
```

| Tham số | Kiểu | Mặc định | Ý nghĩa |
|---|---|---|---|
| `_key` | `string` | (bắt buộc) | Khóa cần đọc. |

**Trả về:** giá trị thuộc tính `Value`. File chưa có, file rỗng, khóa rỗng, hoặc không tìm thấy khóa thì trả về `null`. Khóa đã có nhưng `Value` rỗng thì trả về `""` (không phải `null`).

Không ném lỗi khi thiếu file hay thiếu khóa. File XML hỏng ném `XmlException`.

```csharp
var config = new XML("config/app.xml");
string? theme = config.GetValue("Theme"); // null nếu chưa có; "" nếu Value rỗng
```

#### `GetValue(string _key, string _defaultValue)`

```csharp
string GetValue(string _key, string _defaultValue)
```

| Tham số | Kiểu | Mặc định | Ý nghĩa |
|---|---|---|---|
| `_key` | `string` | (bắt buộc) | Khóa cần đọc. |
| `_defaultValue` | `string` | (bắt buộc) | Giá trị dùng khi khóa chưa có, hoặc `Value` rỗng / chỉ khoảng trắng. |

**Trả về:** giá trị đọc được nếu không rỗng; nếu không có khóa hoặc `Value` rỗng / chỉ khoảng trắng thì trả về `_defaultValue`.

```csharp
string theme = config.GetValue("Theme", "Light");
// thiếu khóa, Value="" hoặc Value="   " đều cho "Light"
```

#### `TryGetValue(string _key, out string? _value)`

```csharp
bool TryGetValue(string _key, out string? _value)
```

| Tham số | Kiểu | Mặc định | Ý nghĩa |
|---|---|---|---|
| `_key` | `string` | (bắt buộc) | Khóa cần đọc. |
| `_value` | `out string?` | | Giá trị đọc được, hoặc `null` nếu không có khóa hoặc `Value` rỗng / chỉ khoảng trắng. |

**Trả về:** `true` chỉ khi tìm thấy khóa **và** `Value` không rỗng, không chỉ khoảng trắng. `false` khi file/khóa chưa có, hoặc `Value` rỗng / chỉ khoảng trắng (lúc ấy `_value` là `null`).

```csharp
if (config.TryGetValue("Theme", out var theme))
{
    // theme là giá trị không rỗng
}
```

#### `GetValue<T>(string _key)`

```csharp
T? GetValue<T>(string _key)
```

Đọc rồi chuyển sang kiểu `T`. Không có khóa, `Value` rỗng / chỉ khoảng trắng, hoặc không chuyển được thì trả về `default` (`0`, `false`, `null`, ...). Không ném lỗi vì sai định dạng.

```csharp
int fontSize = config.GetValue<int>("FontSize"); // 0 nếu thiếu hoặc không phải số
```

#### `GetValue<T>(string _key, T _defaultValue)`

```csharp
T GetValue<T>(string _key, T _defaultValue)
```

Như trên, nhưng trả về `_defaultValue` khi không có khóa, `Value` rỗng / chỉ khoảng trắng, không chuyển được, hoặc giá trị sau khi chuyển là `null`.

```csharp
int fontSize = config.GetValue("FontSize", 12);
bool fullScreen = config.GetValue("IsFullScreen", false);
```

#### `TryGetValue<T>(string _key, out T? _value)`

```csharp
bool TryGetValue<T>(string _key, out T? _value)
```

**Trả về:** `true` chỉ khi có khóa, `Value` không rỗng / không chỉ khoảng trắng, **và** chuyển kiểu thành công. `_value` nhận giá trị đã chuyển.

```csharp
if (config.TryGetValue<int>("FontSize", out var size))
{
    // size là số đã đọc
}
```

#### `SetValue(string _key, string? _value)`

```csharp
void SetValue(string _key, string? _value)
```

| Tham số | Kiểu | Mặc định | Ý nghĩa |
|---|---|---|---|
| `_key` | `string` | (bắt buộc) | Khóa. Không được rỗng hoặc chỉ khoảng trắng. |
| `_value` | `string?` | (bắt buộc) | Giá trị. `null` được ghi thành chuỗi rỗng. |

Khóa đã có thì cập nhật `Value`. Chưa có thì thêm `<Setting>`. File chưa có thì được tạo. Ghi ngay xuống đĩa.

**Ngoại lệ:** `ArgumentException` ("Khóa cài đặt không được rỗng.", tham số `_key`). Lỗi đĩa có thể ném `IOException` / `UnauthorizedAccessException`.

```csharp
config.SetValue("Theme", "Dark");
```

Kết quả:

```xml
<?xml version="1.0" encoding="utf-8"?>
<Configuration>
  <Setting Key="Theme" Value="Dark" />
</Configuration>
```

#### `SetValue<T>(string _key, T _value)`

```csharp
void SetValue<T>(string _key, T _value)
```

Chuyển `_value` sang chuỗi theo văn hóa bất biến rồi gọi `SetValue(string, string?)`. `null` thành chuỗi rỗng. Cùng quy tắc khóa rỗng như trên.

```csharp
config.SetValue("FontSize", 14);
config.SetValue("Ratio", 1.5);
config.SetValue("IsFullScreen", true);
```

Kết quả:

```xml
<?xml version="1.0" encoding="utf-8"?>
<Configuration>
  <Setting Key="FontSize" Value="14" />
  <Setting Key="Ratio" Value="1.5" />
  <Setting Key="IsFullScreen" Value="True" />
</Configuration>
```

#### `DeleteValue(string _key)`

```csharp
bool DeleteValue(string _key)
```

Xóa phần tử `<Setting>` có khóa đó.

**Trả về:** `true` nếu đã xóa. `false` nếu khóa rỗng, file chưa có, hoặc không có khóa đó. Không ném lỗi khi thiếu khóa.

```csharp
bool removed = config.DeleteValue("Theme");
```

### API phần tử và thuộc tính

Các hàm này làm việc với mọi phần tử, không chỉ `<Setting>`.

#### `GetElements(string _elementName)`

```csharp
List<XElement> GetElements(string _elementName)
```

| Tham số | Kiểu | Mặc định | Ý nghĩa |
|---|---|---|---|
| `_elementName` | `string` | (bắt buộc) | Tên phần tử con trực tiếp của gốc. |

**Trả về:** danh sách các phần tử cùng tên. File chưa có, gốc không có, hoặc không có phần tử đó thì trả về danh sách rỗng (không phải `null`).

Phần tử trả về thuộc một tài liệu vừa đọc. Sửa chúng trong bộ nhớ **không** ghi xuống đĩa; hãy dùng `UpdateAttribute`, `DeleteElement`, ...

```csharp
List<XElement> windows = config.GetElements("Window");
```

#### `GetElement(string _elementName, string _attributeName, string _attributeValue)`

```csharp
XElement GetElement(string _elementName, string _attributeName, string _attributeValue)
```

| Tham số | Kiểu | Mặc định | Ý nghĩa |
|---|---|---|---|
| `_elementName` | `string` | (bắt buộc) | Tên phần tử. |
| `_attributeName` | `string` | (bắt buộc) | Tên thuộc tính để tìm. |
| `_attributeValue` | `string` | (bắt buộc) | Giá trị thuộc tính (so khớp nguyên chuỗi, phân biệt hoa thường). |

**Trả về:** phần tử đầu tiên khớp, hoặc `null` nếu không có. Khai báo không phải `XElement?`, nhưng thực tế có thể là `null`.

```csharp
XElement main = config.GetElement("Window", "Id", "Main");
```

#### `GetChildElements(string _parentName, string _parentAttrName, string _parentAttrValue, string _childName)`

```csharp
List<XElement> GetChildElements(
    string _parentName,
    string _parentAttrName,
    string _parentAttrValue,
    string _childName)
```

| Tham số | Kiểu | Mặc định | Ý nghĩa |
|---|---|---|---|
| `_parentName` | `string` | (bắt buộc) | Tên phần tử cha. |
| `_parentAttrName` | `string` | (bắt buộc) | Thuộc tính để nhận ra cha. |
| `_parentAttrValue` | `string` | (bắt buộc) | Giá trị thuộc tính của cha. |
| `_childName` | `string` | (bắt buộc) | Tên phần tử con. |

**Trả về:** các phần tử con trực tiếp. Cha không có hoặc file chưa có thì danh sách rỗng.

```csharp
var buttons = config.GetChildElements("Window", "Id", "Main", "Control");
```

#### `GetAttribute(XElement _element, string _attributeName)`

```csharp
string GetAttribute(XElement _element, string _attributeName)
```

| Tham số | Kiểu | Mặc định | Ý nghĩa |
|---|---|---|---|
| `_element` | `XElement` | (bắt buộc) | Phần tử đã lấy được. |
| `_attributeName` | `string` | (bắt buộc) | Tên thuộc tính. |

**Trả về:** giá trị thuộc tính, hoặc `null` nếu `_element` là `null` hay không có thuộc tính đó. Không đọc file. Không ném lỗi khi thiếu thuộc tính.

```csharp
string width = config.GetAttribute(main, "Width");
```

#### `AddElement(...)`

```csharp
void AddElement(
    string _elementName,
    Dictionary<string, string> _attributes,
    string? _parentElementName = "",
    string? _parentAttrName = "",
    string? _parentAttrValue = "",
    string? _checkAttrName = "",
    string? _checkAttrValue = "")
```

| Tham số | Kiểu | Mặc định | Ý nghĩa |
|---|---|---|---|
| `_elementName` | `string` | (bắt buộc) | Tên phần tử mới. Phải là tên XML hợp lệ. |
| `_attributes` | `Dictionary<string, string>` | (bắt buộc) | Các attribute. `null` được coi như không có attribute. |
| `_parentElementName` | `string?` | `""` | Tên cha. Để trống thì thêm vào gốc. |
| `_parentAttrName` | `string?` | `""` | Attribute nhận ra cha. |
| `_parentAttrValue` | `string?` | `""` | Giá trị attribute của cha. |
| `_checkAttrName` | `string?` | `""` | Attribute dùng để phát hiện trùng. |
| `_checkAttrValue` | `string?` | `""` | Giá trị xem là trùng. |

Chỉ tìm cha khi **cả ba** `_parentElementName`, `_parentAttrName`, `_parentAttrValue` đều khác rỗng. Chỉ kiểm tra trùng khi cả `_checkAttrName` và `_checkAttrValue` đều khác rỗng.

**Hành vi đặc biệt:**

- File chưa có thì được tạo.
- Không tìm thấy cha: ghi một dòng ra `Console` (`Không tìm thấy parent: ...`) và **thoát, không ném lỗi, không thêm**.
- Đã tồn tại phần tử trùng: ghi ra `Console` (`Đã tồn tại ... → bỏ qua.`) và thoát, không ghi đè.

```csharp
config.AddElement(
    "Window",
    new Dictionary<string, string>
    {
        ["Id"] = "Main",
        ["Width"] = "1280",
        ["Height"] = "720"
    });

config.AddElement(
    "Control",
    new Dictionary<string, string> { ["Id"] = "Ok", ["Text"] = "Đồng ý" },
    _parentElementName: "Window",
    _parentAttrName: "Id",
    _parentAttrValue: "Main");

config.AddElement(
    "Window",
    new Dictionary<string, string> { ["Id"] = "Main", ["Width"] = "1" },
    _checkAttrName: "Id",
    _checkAttrValue: "Main"); // bỏ qua vì đã có Id="Main"
```

Kết quả (lần thêm thứ ba bị bỏ qua):

```xml
<?xml version="1.0" encoding="utf-8"?>
<Configuration>
  <Window Id="Main" Width="1280" Height="720">
    <Control Id="Ok" Text="Đồng ý" />
  </Window>
</Configuration>
```

#### `UpdateAttribute(...)`

```csharp
bool UpdateAttribute(
    string _elementName,
    string _keyAttrName,
    string _keyAttrValue,
    string _attrName,
    string _newValue,
    string? _parentElementName = "",
    string? _parentAttrName = "",
    string? _parentAttrValue = "")
```

| Tham số | Kiểu | Mặc định | Ý nghĩa |
|---|---|---|---|
| `_elementName` | `string` | (bắt buộc) | Tên phần tử cần sửa. |
| `_keyAttrName` | `string` | (bắt buộc) | Attribute khóa để tìm phần tử. |
| `_keyAttrValue` | `string` | (bắt buộc) | Giá trị khóa. |
| `_attrName` | `string` | (bắt buộc) | Attribute cần ghi. Chưa có thì được thêm. |
| `_newValue` | `string` | (bắt buộc) | Giá trị mới. |
| `_parentElementName` | `string?` | `""` | Tên cha (nếu phần tử nằm trong cha). Để trống thì tìm ở gốc. |
| `_parentAttrName` | `string?` | `""` | Attribute của cha. |
| `_parentAttrValue` | `string?` | `""` | Giá trị attribute của cha. |

**Trả về:** `true` nếu đã cập nhật và ghi file. `false` nếu file chưa có hoặc không tìm thấy phần tử. Không tạo file mới khi chỉ cập nhật.

```csharp
config.UpdateAttribute("Window", "Id", "Main", "Width", "1600");
config.UpdateAttribute(
    "Control", "Id", "Ok", "Text", "OK",
    _parentElementName: "Window",
    _parentAttrName: "Id",
    _parentAttrValue: "Main");
```

#### `DeleteElement(...)`

```csharp
bool DeleteElement(
    string _elementName,
    string _keyAttrName,
    string _keyAttrValue,
    string? _parentElementName = "",
    string? _parentAttrName = "",
    string? _parentAttrValue = "")
```

Xóa phần tử khớp khóa (và cha, nếu chỉ định). Xóa phần tử cha sẽ kéo theo mọi phần tử con.

**Trả về:** `true` nếu đã xóa. `false` nếu file hoặc phần tử không có.

```csharp
config.DeleteElement(
    "Control", "Id", "Ok",
    _parentElementName: "Window",
    _parentAttrName: "Id",
    _parentAttrValue: "Main");
```

Kết quả:

```xml
<?xml version="1.0" encoding="utf-8"?>
<Configuration>
  <Window Id="Main" Width="1600" Height="720" />
</Configuration>
```

### API đối tượng (`GetAllAs` / `GetAs` / `AddAs` / `UpdateAs` / `DeleteAs`)

Các hàm này ánh xạ giữa đối tượng C# và phần tử XML (hỗ trợ lồng nhau). Thuộc tính phải là public instance, có getter; khi đọc còn cần setter.

`T` phải là lớp có constructor không tham số với `GetAllAs` / `GetAs`. `AddAs` / `UpdateAs` / `DeleteAs` chỉ yêu cầu `T : class`.

Khi `_elementName` là `null`, `""` hoặc chỉ khoảng trắng, tên phần tử lấy theo `typeof(T).Name`. Với overload interface, tên lấy theo **`TConcrete`**, không phải tên interface.

`AddAs` / `UpdateAs` / `DeleteAs` chỉ làm việc với phần tử **con trực tiếp của gốc**, không đi vào phần tử cha.

Kiểu đơn giản khi ánh xạ đối tượng: kiểu nguyên thủy, `string`, `decimal`, `DateTime`, `DateTimeOffset`, `Guid`, `TimeSpan`, enum (và dạng nullable của chúng). `List<T>`, `IList<T>`, `ICollection<T>`, `IEnumerable<T>` được coi là danh sách. Mảng (`T[]`) không được hỗ trợ.

Khi đọc thuộc tính của đối tượng, `Convert.ChangeType` dùng **văn hóa hiện tại của luồng**, không phải văn hóa bất biến (khác với `GetValue<T>`). `Enum.Parse` khi đọc đối tượng **phân biệt hoa thường**.

#### `GetAllAs<T>(string? _elementName = "")`

```csharp
List<T> GetAllAs<T>(string? _elementName = "") where T : class, new()
```

| Tham số | Kiểu | Mặc định | Ý nghĩa |
|---|---|---|---|
| `_elementName` | `string?` | `""` | Tên phần tử. Rỗng thì dùng tên lớp `T`. |

**Trả về:** danh sách đối tượng. File chưa có hoặc không có phần tử thì danh sách rỗng.

```csharp
List<Contact> contacts = config.GetAllAs<Contact>();
// tương đương GetAllAs<Contact>("Contact")
```

#### `GetAllAs<TInterface, TConcrete>(string? _elementName = "")`

```csharp
List<TInterface> GetAllAs<TInterface, TConcrete>(string? _elementName = "")
    where TConcrete : class, TInterface, new()
```

Đọc các phần tử thành `TConcrete` rồi trả về như `TInterface`. Tên phần tử mặc định là `typeof(TConcrete).Name`.

```csharp
List<IContact> contacts = config.GetAllAs<IContact, Contact>();
```

#### `GetAs<T>(string _elementName, string _keyAttrName, string _keyAttrValue)`

```csharp
T GetAs<T>(string _elementName, string _keyAttrName, string _keyAttrValue)
    where T : class, new()
```

| Tham số | Kiểu | Mặc định | Ý nghĩa |
|---|---|---|---|
| `_elementName` | `string` | (bắt buộc) | Tên phần tử. Rỗng hoặc khoảng trắng thì dùng tên lớp `T`. |
| `_keyAttrName` | `string` | (bắt buộc) | Attribute khóa, thường là `"Id"`. |
| `_keyAttrValue` | `string` | (bắt buộc) | Giá trị khóa. |

**Trả về:** đối tượng, hoặc `null` nếu không tìm thấy. Khai báo không phải `T?`, nhưng thực tế có thể là `null`.

```csharp
Contact? an = config.GetAs<Contact>("", "Id", "c1");
Contact? missing = config.GetAs<Contact>("Contact", "Id", "nope"); // null
```

#### `GetAs<TInterface, TConcrete>(...)`

```csharp
TInterface GetAs<TInterface, TConcrete>(
    string _elementName,
    string _keyAttrName,
    string _keyAttrValue)
    where TConcrete : class, TInterface, new()
```

Như `GetAs<T>`, tạo `TConcrete` và trả về như `TInterface`. Không có thì `default` (`null` với kiểu tham chiếu). Tên phần tử mặc định là tên `TConcrete`.

```csharp
IContact? an = config.GetAs<IContact, Contact>("", "Id", "c1");
```

#### `AddAs<T>(T _item, string? _elementName = "")`

```csharp
void AddAs<T>(T _item, string? _elementName = "") where T : class
```

| Tham số | Kiểu | Mặc định | Ý nghĩa |
|---|---|---|---|
| `_item` | `T` | (bắt buộc) | Đối tượng cần ghi. Không được `null`. |
| `_elementName` | `string?` | `""` | Tên phần tử. Rỗng thì dùng tên lớp `T`. |

File chưa có thì được tạo. Thuộc tính `null` bị bỏ qua, không ghi ra XML.

Nếu lớp có thuộc tính **`Id`** và giá trị `Id` khác rỗng, mà gốc đã có phần tử cùng tên với attribute `Id` trùng, hàm ghi ra `Console` (`Đã tồn tại ... với Id = ...`) và **không thêm, không ghi đè**. Lớp không có `Id` thì mỗi lần gọi đều thêm một phần tử mới (có thể trùng).

```csharp
config.AddAs(new Contact
{
    Id = "c1",
    Name = "An",
    Age = 30,
    Home = new Address { City = "Hà Nội", Street = "Láng" },
    Tags = new List<string> { "vip", "hn" },
    Phones = new List<Phone> { new Phone { Number = "0901" } }
});
```

Kết quả:

```xml
<?xml version="1.0" encoding="utf-8"?>
<Configuration>
  <Contact Id="c1" Name="An" Age="30">
    <Home City="Hà Nội" Street="Láng" />
    <Tags>
      <String>vip</String>
      <String>hn</String>
    </Tags>
    <Phones>
      <Phone Number="0901" />
    </Phones>
  </Contact>
</Configuration>
```

#### `UpdateAs<T>(T _item, string _keyProperty = "Id", string? _elementName = "")`

```csharp
bool UpdateAs<T>(T _item, string _keyProperty = "Id", string? _elementName = "")
    where T : class
```

| Tham số | Kiểu | Mặc định | Ý nghĩa |
|---|---|---|---|
| `_item` | `T` | (bắt buộc) | Đối tượng chứa giá trị mới. |
| `_keyProperty` | `string` | `"Id"` | Tên thuộc tính dùng làm khóa (phải có trên lớp, và đã ghi thành attribute). |
| `_elementName` | `string?` | `""` | Tên phần tử. Rỗng thì dùng tên lớp `T`. |

Tìm phần tử ở gốc có attribute `_keyProperty` trùng giá trị, rồi **gộp** vào phần tử đó (không xóa rồi tạo lại, nên dữ liệu lồng nhau được giữ).

- Thuộc tính `null` (kiểu đơn, đối tượng con, hoặc danh sách): **giữ nguyên** XML hiện tại.
- Thuộc tính khác `null`: ghi đè (attribute được thêm nếu chưa có; đối tượng con được gộp đệ quy, hoặc tạo mới nếu chưa có).
- Danh sách rỗng: **xóa** phần tử danh sách tương ứng (cách xóa danh sách).
- Chuỗi rỗng: ghi đè attribute thành rỗng (cách xóa giá trị đơn). Danh sách khác rỗng thì thay toàn bộ nội dung danh sách.

Kiểu giá trị không nullable (`int`, `bool`, `DateTime`, ...) không thể là `null` nên **luôn bị ghi đè**, kể cả `0` hay `false`. Thuộc tính `string` gán mặc định `= ""` cũng luôn bị ghi đè thành rỗng. Muốn cập nhật một phần an toàn: dùng `string?`, `int?`, ... và để `null` các field không đổi; hoặc đọc object ra, sửa, rồi `UpdateAs`. Nếu dùng một lớp khác với lớp lúc thêm (ví dụ lớp chỉ có field nullable), hãy truyền `_elementName` đúng tên phần tử, vì tên mặc định là tên lớp được truyền vào `UpdateAs`.

**Trả về:** `true` nếu đã cập nhật. `false` nếu không có thuộc tính khóa, giá trị khóa rỗng, file chưa có, hoặc không tìm thấy phần tử. Không tạo file khi chỉ cập nhật.

```csharp
// Chỉ đổi tên và tuổi; Home, Tags, Phones giữ nguyên
bool ok = config.UpdateAs(new Contact { Id = "c1", Name = "An Nguyễn", Age = 31 });
```

Kết quả (giả sử trước đó đã có Home, Tags, Phones):

```xml
<?xml version="1.0" encoding="utf-8"?>
<Configuration>
  <Contact Id="c1" Name="An Nguyễn" Age="31">
    <Home City="Hà Nội" Street="Láng" />
    <Tags>
      <String>vip</String>
      <String>hn</String>
    </Tags>
    <Phones>
      <Phone Number="0901" />
    </Phones>
  </Contact>
</Configuration>
```

Xóa danh sách thẻ, giữ phần còn lại (các field khác phải là `null`, nên dùng `string?` / `int?`, hoặc đọc object rồi gán `Tags = new List<string>()`):

```csharp
// Contact dùng Name/Age/Tags kiểu nullable thì chỉ dòng này đủ
config.UpdateAs(new Contact { Id = "c1", Tags = new List<string>() });

// Hoặc đọc ra rồi sửa, phù hợp khi lớp có `string Name { get; set; } = ""` hoặc `int Age`
var contact = config.GetAs<Contact>("", "Id", "c1");
if (contact != null)
{
    contact.Tags = new List<string>();
    config.UpdateAs(contact);
}
```

#### `DeleteAs<T>(T _item, string _keyProperty = "Id", string? _elementName = "")`

```csharp
bool DeleteAs<T>(T _item, string _keyProperty = "Id", string? _elementName = "")
    where T : class
```

Lấy giá trị khóa từ `_item` rồi gọi `DeleteElement` ở gốc (không hỗ trợ phần tử nằm trong cha).

**Trả về:** `true` nếu đã xóa. `false` nếu không có thuộc tính khóa, giá trị khóa rỗng, file chưa có, hoặc không tìm thấy phần tử.

```csharp
bool removed = config.DeleteAs(new Contact { Id = "c1" });
```

Kết quả khi đó là phần tử cuối cùng:

```xml
<?xml version="1.0" encoding="utf-8"?>
<Configuration />
```

### `Reload()`

```csharp
bool Reload()
```

Không tải dữ liệu vào bộ nhớ (lớp không có bộ đệm). Chỉ kiểm tra file có tồn tại, không rỗng, và đọc được hay không.

**Trả về:** `true` nếu đọc được document. `false` nếu `FileName` rỗng, file chưa có, hoặc file rỗng.

**Ngoại lệ:** file XML không hợp lệ hoặc có DTD bị cấm: `XmlException` (và các lỗi đĩa tương tự các hàm đọc khác).

```csharp
bool exists = config.Reload();
```

## Kiểu hỗ trợ của `GetValue<T>` / `SetValue<T>` và văn hóa

`SetValue<T>` ghi chuỗi theo **văn hóa bất biến** (`CultureInfo.InvariantCulture`) nếu kiểu triển khai `IFormattable`. `bool` không phải `IFormattable`, nên được ghi bằng `ToString()` thành `True` / `False`.

`GetValue<T>` / `TryGetValue<T>` cũng đọc theo văn hóa bất biến. Không chuyển được thì trả về `default` / `false`, không ném lỗi (trừ lỗi đọc XML).

| Kiểu | Ví dụ khi ghi | Khi đọc |
|---|---|---|
| `string` | nguyên văn | nguyên văn |
| số nguyên, `decimal`, `double`, `float` | `14`, `1.5` (dấu chấm) | cần dấu chấm, không dùng dấu phẩy |
| `bool` | `True` / `False` | `True`/`False`/`true`/`false` (theo `bool.TryParse`), thêm `"1"` và `"0"` |
| `enum` | tên hằng, ví dụ `Maximized` | `Enum.Parse` **không phân biệt hoa thường** |
| `Guid` | `aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee` | `Guid.Parse` |
| `TimeSpan` | `00:00:30` | `TimeSpan.Parse` invariant |
| `DateTime` | `12/04/2026 22:00:00` (định dạng tổng quát invariant: tháng/ngày/năm) | `DateTime.Parse` invariant, `DateTimeStyles.RoundtripKind` |
| `DateTimeOffset` | tương tự, theo `IFormattable` invariant | `DateTimeOffset.Parse` invariant |
| `T?` (nullable) | như kiểu bên trong; `null` thành chuỗi rỗng | gỡ nullable rồi chuyển |

`SetValue<T>` với `_value` là `null` ghi `Value=""`.

Các kiểu không chuyển được bằng `Convert.ChangeType` (ví dụ một lớp tùy ý) sẽ làm `TryGetValue<T>` trả về `false`. Không dùng `GetValue<T>` cho danh sách hay đối tượng phức tạp; hãy dùng `AddAs` / `GetAs`.

Nhắc lại: ánh xạ đối tượng (`GetAs` / `AddAs`) **không** dùng văn hóa bất biến khi đọc số. Trên máy dùng dấu phẩy thập phân, số trong attribute có dấu chấm có thể đọc sai. Với cài đặt đơn nên dùng `GetValue<T>` / `SetValue<T>`.

## An toàn luồng, ghi file và XXE

- **Trong một tiến trình:** mọi thao tác trên cùng một đường dẫn file (đã chuẩn hóa bằng `Path.GetFullPath`) dùng chung một khóa. Nhiều đối tượng `XML` cùng file không ghi đè nhau trong cùng process. Khóa cho phép vào lại trên cùng một luồng.
- **Không khóa giữa nhiều tiến trình.** Hai ứng dụng cùng ghi một file vẫn có thể đè lên nhau.
- **Ghi an toàn trong một lần gọi:** dữ liệu được ghi ra file tạm cùng thư mục, rồi thay thế file đích (`File.Move(..., overwrite: true)`). Nếu ghi bị ngắt, file đích giữ bản cũ. File tạm sót lại sẽ bị xóa trong `finally`.
- **XXE:** khi đọc, `DtdProcessing.Prohibit` và `XmlResolver = null`. File có `<!DOCTYPE>` / DTD sẽ ném `XmlException`, không nạp thực thể ngoài.
- **Mã hóa khi ghi:** UTF-8, không BOM, có thụt dòng. Các nút chỉ chứa khoảng trắng được bỏ trước khi ghi để căn lề đều. Bình luận nằm ngoài phần tử gốc có thể mất vì document được tạo lại từ gốc.
- Lỗi đĩa (`IOException`, `UnauthorizedAccessException`) không bị nuốt.

## Công thức thường dùng

### Cài đặt ứng dụng WPF (giao diện, ngôn ngữ)

```csharp
using Contellation.Genaral.Heplers;

var config = new XML("config/app.xml");

config.SetValue("Theme", "Dark");
config.SetValue("Language", "vi-VN");

string theme = config.GetValue("Theme", "Light");
string language = config.GetValue("Language", "vi-VN");
```

```xml
<?xml version="1.0" encoding="utf-8"?>
<Configuration>
  <Setting Key="Theme" Value="Dark" />
  <Setting Key="Language" Value="vi-VN" />
</Configuration>
```

### Lưu kích thước và vị trí cửa sổ

```csharp
var config = new XML("config/app.xml");

config.SetValue("Window.Width", 1280);
config.SetValue("Window.Height", 720);
config.SetValue("Window.Left", 80);
config.SetValue("Window.Top", 40);

double width = config.GetValue("Window.Width", 1024);
double height = config.GetValue("Window.Height", 768);
double left = config.GetValue("Window.Left", 0);
double top = config.GetValue("Window.Top", 0);
```

```xml
<?xml version="1.0" encoding="utf-8"?>
<Configuration>
  <Setting Key="Window.Width" Value="1280" />
  <Setting Key="Window.Height" Value="720" />
  <Setting Key="Window.Left" Value="80" />
  <Setting Key="Window.Top" Value="40" />
</Configuration>
```

### Danh sách đối tượng (ví dụ máy chủ)

```csharp
public class ServerInfo
{
    public string Id { get; set; } = "";
    public string Host { get; set; } = "";
    public int Port { get; set; }
}

var config = new XML("config/servers.xml");
config.AddAs(new ServerInfo { Id = "s1", Host = "localhost", Port = 1433 });
config.AddAs(new ServerInfo { Id = "s2", Host = "db.local", Port = 1433 });

List<ServerInfo> servers = config.GetAllAs<ServerInfo>();
ServerInfo? first = config.GetAs<ServerInfo>("", "Id", "s1");
```

```xml
<?xml version="1.0" encoding="utf-8"?>
<Configuration>
  <ServerInfo Id="s1" Host="localhost" Port="1433" />
  <ServerInfo Id="s2" Host="db.local" Port="1433" />
</Configuration>
```

Sửa một máy chủ: nếu `Host` là `string?` và `Port` là `int?`, có thể chỉ gán field cần đổi.

```csharp
config.UpdateAs(new ServerInfo { Id = "s1", Port = 1434 });
// Host vẫn là "localhost"
```

Nếu lớp dùng `string Host { get; set; } = ""` và `int Port`, hãy đọc object ra rồi sửa (nếu không, `Host` sẽ bị ghi thành rỗng và các số khác thành `0`).

Hoặc đọc ra, sửa, rồi `UpdateAs` lại nếu muốn làm việc trên đối tượng đầy đủ:

```csharp
var server = config.GetAs<ServerInfo>("", "Id", "s1");
if (server != null)
{
    server.Port = 1434;
    config.UpdateAs(server);
}
```

## Câu hỏi thường gặp

**Vì sao chưa thấy file?** File chỉ được tạo khi có thao tác ghi. `GetValue` / `GetElements` / `Reload` trên file chưa có không tạo file, trừ khi đang đọc file cũ trong bước chuyển tiếp (xem mục vị trí file). `Reload()` trả về `false` nếu cả file mới lẫn file cũ đều chưa có (hoặc rỗng).

**Gán `ApplicationName` (hoặc Owner, Version) rồi file nằm ở đâu?** Với `new XML()`, `FileName` được tính lại ngay. Muốn khóa một đường dẫn cố định, gán `FileName` hoặc dùng `new XML("đường/dẫn.xml")`.

**Cài đặt cũ trong `properties.cfg` ngay dưới ApplicationData có mất không?** Không. Nếu file mới chưa có, lần đọc dùng file cũ; lần ghi đầu tiên lưu sang thư mục Owner/Name/Version. File cũ được giữ lại.

**`GetValue("theme")` không ra gì dù đã có `Theme`?** Khóa phân biệt hoa thường.

**Khóa có `Value=""` thì nhận gì?** `GetValue(key)` trả về `""`. `GetValue(key, default)` và `GetValue<T>(key, default)` trả về giá trị mặc định. `TryGetValue` trả về `false`, `_value` là `null`.

**`SetValue` báo khóa không được rỗng?** Khóa null, `""` hoặc chỉ khoảng trắng bị từ chối. `DeleteValue` với khóa như vậy trả về `false`, không ném lỗi.

**Sửa `XElement` lấy từ `GetElement` nhưng file không đổi?** Không có hàm `Save()` công khai. Hãy dùng `UpdateAttribute` / `DeleteElement` / `SetValue` / `AddAs` / `UpdateAs`.

**`AddAs` không thêm bản ghi mới?** Nếu lớp có `Id` và `Id` đã tồn tại, hàm bỏ qua và viết ra `Console`. Dùng `UpdateAs` để sửa.

**Làm sao xóa một phần khi `UpdateAs`?** Gán chuỗi rỗng để xóa giá trị đơn. Gán danh sách rỗng để xóa danh sách. Thuộc tính `null` thì giữ nguyên dữ liệu cũ; không có cách riêng để xóa một đối tượng con chỉ bằng `null`. Kiểu `int` / `bool` không nullable và `string` mặc định `""` luôn bị ghi đè — muốn cập nhật một phần hãy dùng kiểu nullable hoặc đọc object ra rồi sửa.

**`AddElement` không thêm gì?** Có thể không tìm thấy cha, hoặc bị trùng theo `_checkAttrName`. Xem cửa sổ Console.

**File XML có `<!DOCTYPE>` đọc bị lỗi?** Đây là chủ đích (chống XXE). Bỏ DTD khỏi file cấu hình.

**Hai chương trình cùng ghi một file?** Khóa chỉ có trong một tiến trình. Không dựa vào lớp này để đồng bộ giữa nhiều process.

**Dùng trên Blazor WebAssembly?** Không: không có hệ thống file ApplicationData như máy tính.

**Singleton DI ghi nhầm file?** `ConfigureServices` tạo `XML()` với file mặc định. Cần file riêng thì đăng ký bằng tay: `services.AddSingleton<In_XML>(_ => new XML("config/app.xml"));`.
