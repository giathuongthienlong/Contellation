# Contellation.Genaral.QRCoder

## Tổng quan

Shared Project tạo mã QR (PNG / SVG / Base64 / data URI) không dùng GDI+, chạy được trên Windows, Linux, macOS và web.

| Thành phần | Vị trí | Vai trò |
|---|---|---|
| API tĩnh | `QRCodeHelper.cs` | Một dòng tạo PNG/SVG/Base64 |
| Interface | `../Contellation.General.Interfaces/QRCoder/In_QRCode.cs` | `In_QRCode` |
| DI | `QRCodeService.cs` | Cài `In_QRCode` |
| Payload | `PayloadGenerators/` | WiFi, URL, OTP, email, SMS... |

## Tính năng chính

- Nhận chuỗi thường hoặc `Payload`.
- Màu HEX (`#RGB`, `#RRGGBB`, `#RRGGBBAA`).
- Mức sửa lỗi `ECCLevel` (mặc định Q với chuỗi).

## Cài đặt / Nhúng Shared Project

```xml
<UseContellationQRCoder>true</UseContellationQRCoder>
```

Khi bật QRCoder, MSBuild tự bật Interfaces / Enums / Structs / Exceptions / Extensions.

## Ví dụ sử dụng

```csharp
byte[] png = QRCodeHelper.ToPng("https://example.com");
string svg = QRCodeHelper.ToSvg("WIFI:T:WPA;S:MyNet;P:secret;;");
```

## Lưu ý

- `PngByteQRCode` / `SvgQRCode` không phụ thuộc GDI+.
- Quy ước code: [CODING_CONVENTIONS.md](../CODING_CONVENTIONS.md).
