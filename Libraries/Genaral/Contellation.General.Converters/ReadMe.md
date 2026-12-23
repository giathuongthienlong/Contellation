# Contellation.General.Converters

## Tổng quan

Chuyển đổi class ↔ mảng chuỗi / `DataTable`.

## Tính năng chính

- `ClassToArray` — tên/giá trị thuộc tính thành `string[]`
- `TypeData` — `IList<T>` ↔ `DataTable`

## Cài đặt / Nhúng Shared Project

```xml
<UseContellationConverters>true</UseContellationConverters>
```

## Ví dụ sử dụng

```csharp
DataTable table = TypeData.ConvertListToDataTable(items);
```

## Lưu ý

Quy ước: [CODING_CONVENTIONS.md](../CODING_CONVENTIONS.md).
