# Contellation.Genaral.Enums

## Tổng quan

Enum dùng chung cho Https và QRCoder.

## Tính năng chính

- `Https/E_Api` — phương thức HTTP
- Các enum payload/ECC của QRCoder

## Cài đặt / Nhúng Shared Project

```xml
<UseContellationEnums>true</UseContellationEnums>
```

## Ví dụ sử dụng

```csharp
await api.SendAsync<object, object>(E_Api.Get, "health");
```

## Lưu ý

Quy ước: [CODING_CONVENTIONS.md](../CODING_CONVENTIONS.md).
