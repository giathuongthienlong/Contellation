# Contellation.General.Interfaces

## Tổng quan

Shared Project chứa các interface tiền tố `In_` dùng cho DI và kiểm thử.

## Tính năng chính

- `In_XML`, `In_HttpConnect`, `In_Connect`, `In_SqlExecute`, `In_QRCode`
- XML doc tiếng Việt trên API công khai

## Cài đặt / Nhúng Shared Project

```xml
<UseContellationInterfaces>true</UseContellationInterfaces>
```

Khi tắt `UseContellationQRCoder`, file `QRCoder/In_QRCode.cs` được loại khỏi biên dịch để tránh phụ thuộc vòng.

## Ví dụ sử dụng

```csharp
services.AddHttpClient<In_HttpConnect, HttpConnect>();
services.AddSingleton<In_QRCode, QRCodeService>();
```

## Lưu ý

Quy ước: [CODING_CONVENTIONS.md](../CODING_CONVENTIONS.md).
