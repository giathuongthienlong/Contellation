# Scheduletimeline + TimeBar

`ui:Scheduletimeline` vẽ lịch công việc theo dòng thời gian (nhiều luồng `TimelinerItem`, mỗi luồng nhiều `TimelinerJob`).
Từ đợt này **`ui:TimeBar` được ghép vào bên dưới** làm thanh điều hướng thời gian:

- Kéo / cuộn trên TimeBar → dòng thời gian cuộn theo (`SelectedTime` hai chiều).
- Kéo / cuộn dòng thời gian → TimeBar cập nhật theo tâm khung nhìn.
- Các job được tô thành **hotspot** trên TimeBar để thấy nhanh khoảng thời gian có việc.
- Đường nét đứt màu nhấn trên dòng thời gian = `SelectedTime`; vạch đỏ = `Now`.

## Khai báo

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

Style: `DateTimes/Scheduletimelines/Scheduletimeline.xaml`, `DateTimes/TimeBars/TimeBar.xaml` (đã merge trong `Generic/Contellation.xaml`).

## Thuộc tính `ui:Scheduletimeline`

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `Data` | `TimelinerData` | `null` | Dữ liệu: `Items` (luồng) → `Jobs` (`Name`, `Begin`, `End`, `Color`, `TextUp/Down/Right`, `IsStripedColor`, `CustomObject`). |
| `ShowTimeBar` | `bool` | `true` | Hiện TimeBar bên dưới. |
| `SelectedTime` | `DateTime` | giờ hiện tại | Tâm khung nhìn; hai chiều mặc định. Gán từ ngoài → dòng thời gian cuộn tới. |
| `Now` | `DateTime` | giờ hiện tại | Vị trí vạch "bây giờ". |
| `TrackNow` | `bool` | `false` | Tự cập nhật `Now`. |
| `LeftEdge` / `RightEdge` | `DateTime` | - | Hai mép khung nhìn (thay đổi khi kéo/zoom). |
| `DataTemplatePopup` | `DataTemplate` | `ScheduletimelineJobPopupTemplate` | Template popup khi rê chuột lên job. |

Sự kiện: `SelectedTimeChanged` (`RoutedPropertyChangedEventHandler<DateTime>`).

## Thuộc tính `ui:TimeBar` (dùng riêng cũng được)

| Thuộc tính | Kiểu | Mô tả |
|---|---|---|
| `SelectedTime` | `DateTime` | Thời điểm đang chọn (giữa thanh). |
| `Hotspots` | `Collection<DateTimeRange>` | Các khoảng tô nổi; thay đổi được vẽ lại ngay. |
| `HotspotsBrush` | `Brush` | Màu hotspot. |
| `ShowSpeStr` / `SpeStr` | `bool` / `string` (chỉ đọc từ ngoài) | Hiện nhãn độ chia hiện tại. |
| `TimeFormat` | `string` | Định dạng chữ thời gian. |

Sự kiện: `TimeChanged`.

## Ví dụ

```xml
<ui:Scheduletimeline Height="320"
                     Data="{Binding Timeline}"
                     ShowTimeBar="True"
                     SelectedTime="{Binding FocusTime}"
                     SelectedTimeChanged="OnTimelineMoved" />
```

```csharp
Timeline = new TimelinerData
{
    Items =
    {
        new TimelinerItem
        {
            Name = "Máy 01",
            Jobs =
            {
                new TimelinerJob { Name = "Ca sáng", Begin = DateTime.Today.AddHours(6), End = DateTime.Today.AddHours(14) },
                new TimelinerJob { Name = "Bảo trì", Begin = DateTime.Today.AddHours(15), End = DateTime.Today.AddHours(17), IsStripedColor = true }
            }
        }
    }
};
FocusTime = DateTime.Now;
```

```xml
<!-- TimeBar độc lập -->
<ui:TimeBar Height="60" SelectedTime="{Binding Moment, Mode=TwoWay}" ShowSpeStr="True" />
```

## Thay đổi / chuyển từ cách cũ

- `TimeBar.xaml` trước là bản sao style Calendar (kèm style ngầm định cho `Calendar` gốc) → nay chỉ chứa style của `ui:TimeBar` (`DefaultTimeBarStyle`).
- `Scheduletimeline` có `DefaultStyleKey` riêng; màu theo khoá chủ đề (`SeparatorBrush`, `DangerBrush`, `AccentBrush`, `ControlForeground`, ...).
- Chữ tên luồng dùng `Foreground` của control (trước là trắng cố định).
