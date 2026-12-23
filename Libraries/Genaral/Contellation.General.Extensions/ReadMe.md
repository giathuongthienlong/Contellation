# Contellation.General.Extensions

## Tổng quan

Shared Project extension và lớp nền `OnChanged` (`INotifyPropertyChanged`).

## Tính năng chính

- `Inputs/OnChanged.cs` — triển khai `INotifyPropertyChanged` + `SetProperty`
- Extension nội bộ hỗ trợ QRCoder

## Cài đặt / Nhúng Shared Project

```xml
<UseContellationExtensions>true</UseContellationExtensions>
```

## Ví dụ sử dụng

```csharp
public class MyVm : OnChanged
{
    private string _title = string.Empty;
    public string Title { get => _title; set => SetProperty(ref _title, value); }
}
```

## Lưu ý

Khi tắt QRCoder, `CustomExtensions.cs` (phụ thuộc Attribute của QRCoder) được loại khỏi biên dịch.
