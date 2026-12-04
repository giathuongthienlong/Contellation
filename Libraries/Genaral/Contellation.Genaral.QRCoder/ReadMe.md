# QRCoder

Thư mục này là phần tạo mã QR của `Contellation.Genaral`, dựa trên thư viện QRCoder và được tách theo cấu trúc shared project mới:

| Thành phần | Vị trí | Vai trò |
|---|---|---|
| Cách dùng đơn giản | `QRCodeHelper.cs` | Lớp static tạo PNG, Base64, data URI và SVG. Không cần tự tạo generator hay renderer. |
| Interface | `../Contellation.General.Interfaces/QRCoder/In_QRCode.cs` | `In_QRCode`: cùng các hàm với `QRCodeHelper`, dùng khi tiêm qua DI. |
| Cài đặt DI | `QRCodeService.cs` | Lớp `QRCodeService`, cài `In_QRCode`, chuyển tiếp sang `QRCodeHelper`. |
| Payload | `PayloadGenerators/` | Dựng nội dung chuyên biệt: WiFi, URL, OTP, email, SMS, ... |
| Enum | `../Contellation.Genaral.Enums/QRCoder/` | `ECCLevel` và các enum của payload. |

PNG và SVG của `QRCodeHelper` dùng `PngByteQRCode` và `SvgQRCode`. Hai bộ vẽ này tự ghi dữ liệu, **không dùng GDI+**, nên chạy được trên Windows, Linux, macOS và web.

## Tính năng

- Một dòng để lấy PNG (`byte[]`), chuỗi Base64, data URI (`img src`) hoặc SVG.
- Nhận chuỗi thường hoặc một `Payload` (WiFi, URL, mã OTP, ...).
- Màu tùy chọn bằng chuỗi HEX: `#RGB`, `#RRGGBB`, `#RRGGBBAA`.
- Mức sửa lỗi mặc định: `ECCLevel.Q` với chuỗi; với payload thì `ECCLevel.Default` (giữ mức của payload, payload không đặt thì là M).
- Số pixel mỗi ô mặc định là 20.
- API cũ của QRCoder (`QRCodeGenerator`, `PngByteQRCode`, `SvgQRCode`, payload, ...) vẫn giữ nguyên.

## Hướng dẫn sử dụng

```csharp
using Contellation.Genaral.QRCoder;
using Contellation.Genaral.Enums.QRCoder;
using Contellation.General.Interfaces.QRCoder;
```

### 1. PNG, Base64, data URI, SVG

```csharp
byte[] png = QRCodeHelper.ToPng("https://example.com");

// Đổi kích thước và mức sửa lỗi
byte[] pngLarge = QRCodeHelper.ToPng("https://example.com", _pixelsPerModule: 10, _ecc: ECCLevel.M);

// Màu HEX
byte[] pngColor = QRCodeHelper.ToPng(
    "https://example.com",
    _darkColorHex: "#1B4F72",
    _lightColorHex: "#FFFFFF");

string base64 = QRCodeHelper.ToPngBase64("https://example.com");
string dataUri = QRCodeHelper.ToDataUri("https://example.com");
// data:image/png;base64,...

string svg = QRCodeHelper.ToSvg("https://example.com");
```

Tham số công khai có tiền tố `_`. Khi truyền theo tên phải viết đúng, ví dụ `_pixelsPerModule:`, `_ecc:`, `_darkColorHex:`.

### 2. WPF

`BitmapImage` của WPF đọc được PNG mà không cần `System.Drawing`:

```csharp
using System.IO;
using System.Windows.Media.Imaging;

byte[] png = QRCodeHelper.ToPng("https://example.com");

var image = new BitmapImage();
using (var ms = new MemoryStream(png))
{
    image.BeginInit();
    image.CacheOption = BitmapCacheOption.OnLoad;
    image.StreamSource = ms;
    image.EndInit();
}
image.Freeze();

// Gán vào Image trên giao diện
// MyImage.Source = image;
```

SVG là chuỗi. WPF không hiển thị SVG trực tiếp; nếu cần ảnh trong WPF thì dùng PNG.

### 3. Web API

Trả file PNG:

```csharp
[HttpGet("qr.png")]
public IActionResult GetQrPng(string text)
{
    byte[] png = QRCodeHelper.ToPng(text);
    return File(png, "image/png");
}
```

Trả data URI để gắn vào `<img src="...">`:

```csharp
[HttpGet("qr-data-uri")]
public IActionResult GetQrDataUri(string text)
{
    string dataUri = QRCodeHelper.ToDataUri(text);
    return Ok(new { dataUri });
}
```

```html
<img src="data:image/png;base64,..." alt="QR" />
```

Trả SVG:

```csharp
[HttpGet("qr.svg")]
public IActionResult GetQrSvg(string text)
{
    string svg = QRCodeHelper.ToSvg(text);
    return Content(svg, "image/svg+xml");
}
```

### 4. Payload (WiFi, URL, OTP)

```csharp
using Contellation.Genaral.Enums.QRCoder;

// WiFi
var wifi = new WiFi("TenMang", "matkhau", Authentication.WPA2);
byte[] wifiPng = QRCodeHelper.ToPng(wifi);

// URL
var url = new Url("https://example.com");
string urlSvg = QRCodeHelper.ToSvg(url);

// OTP (TOTP) cho ứng dụng xác thực
var otp = new OneTimePassword
{
    Secret = "JBSWY3DPEHPK3PXP",
    Issuer = "Contellation",
    Label = "user@example.com"
};
string otpDataUri = QRCodeHelper.ToDataUri(otp);
```

Với payload, không truyền `_ecc` nếu payload đã quy định mức sửa lỗi. Nếu truyền một mức khác mức payload yêu cầu, `QRCodeGenerator` sẽ ném `ArgumentOutOfRangeException`.

### 5. DI

`GeneralService.ConfigureServices` đã đăng ký:

```csharp
services.AddSingleton<In_QRCode, QRCodeService>();
```

Tiêm `In_QRCode` vào nơi dùng:

```csharp
public class QrController
{
    private readonly In_QRCode _qr;

    public QrController(In_QRCode qr) => _qr = qr;

    public byte[] Build(string text) => _qr.ToPng(text);
}
```

Gọi static `QRCodeHelper` cũng được, không bắt buộc dùng DI.

## Danh sách hàm

Cả `QRCodeHelper` (static) và `In_QRCode` / `QRCodeService` có cùng các hàm:

| Hàm | Tác dụng |
|---|---|
| `ToPng(string, ...)` | PNG từ chuỗi. Trả `byte[]`. |
| `ToPng(Payload, ...)` | PNG từ payload. |
| `ToPngBase64(...)` | PNG dạng chuỗi Base64, không có tiền tố. |
| `ToDataUri(...)` | PNG dạng `data:image/png;base64,...`. |
| `ToSvg(...)` | SVG dạng chuỗi XML. |

Tham số chung: `_pixelsPerModule` (mặc định 20), `_ecc`, `_darkColorHex`, `_lightColorHex`, `_drawQuietZones` (mặc định true).

## Lưu ý

- Lớp vẽ `Bitmap` của QRCoder (`QRCode`, `ArtQRCode`) và logo dạng `Bitmap` của SVG nằm sau `#if SYSTEM_DRAWING`. Project hiện **không** định nghĩa `SYSTEM_DRAWING`, nên các lớp đó không được biên dịch. Chúng phụ thuộc GDI+ và chỉ dành cho Windows. Đừng dùng chúng làm đường mặc định trên Linux / web.
- `Base64QRCode` với `ImageType.Png` dùng `PngByteQRCode` (không GDI+). Kiểu ảnh khác ném `PlatformNotSupportedException` khi không bật `SYSTEM_DRAWING`.
- Package `System.Drawing.Common` 6.0.0 vẫn được khai báo trong `Contellation.Genaral.csproj`. Assembly đã biên dịch chỉ tham chiếu `System.Drawing.Primitives` (kiểu `Color`, `Size`, ... dùng chung được). `QRCodeHelper` nhận màu bằng HEX nên không đưa `System.Drawing.Color` vào API mới.
- `OoneTimePasswordAuthAlgorithm` là tên enum cũ (thừa chữ `o`) của QRCoder, đã đánh dấu `[Obsolete]` và trỏ sang `OneTimePasswordAuthAlgorithm`. Giữ lại để không phá API cũ.
- Mỗi lần gọi `QRCodeHelper` tự giải phóng `QRCodeData` và renderer. Nơi gọi không cần `Dispose`.
- `pixelsPerModule` nhỏ hơn 1 ném `ArgumentOutOfRangeException`. Màu HEX sai định dạng ném `ArgumentException`.
