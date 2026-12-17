# DateTimes — ngày, giờ, lịch

```xml
xmlns:ui="http://schemas.contellation.com/wpf"   <!-- hoặc clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom -->
xmlns:icons="http://schemas.contellation.com/icons"
```

| Control | Hướng dẫn |
|---|---|
| `DateTimePicker` | [DateTimePickers/Readme.md](DateTimePickers/Readme.md) |
| `Scheduletimeline`, `TimeBar` | [Scheduletimelines/ReadMe.md](Scheduletimelines/ReadMe.md) |
| `CalendarDatePicker` | mục 1 |
| `DatePicker` | mục 2 |
| `CalendarWithClock`, `ListClock` | mục 3 |
| `FlipClock` | mục 4 |
| `TimeBar` dùng riêng | mục 5 |

## 1. CalendarDatePicker — nút mở lịch

```xml
<ui:CalendarDatePicker Content="Chọn ngày" Date="{Binding DueDate}" IsTodayHighlighted="True" FirstDayOfWeek="Monday" />
```

`Date` mặc định binding hai chiều. `IsCalendarOpen` mở hoặc đóng lịch.

## 2. DatePicker

```xml
<ui:DatePicker SelectedDate="{Binding BirthDate}" PlaceholderText="dd/MM/yyyy" />
```

- Có thêm `PlaceholderText` và `IsTextSelectionEnabled`.
- **Style:** `DefaultDatePickerStyle`. `Calendar` gốc dùng `DefaultCalendarStyle`.

## 3. CalendarWithClock / ListClock

```xml
<ui:CalendarWithClock SelectedDateTime="{Binding Start}" ShowConfirmButton="True" Confirmed="OnConfirmed" />
<ui:ListClock SelectedTime="{Binding Time}" TimeFormat="HH:mm" />
```

- **CalendarWithClock:**
  - `SelectedDateTime`, `DisplayDateTime`, `DateTimeFormat`, `ShowConfirmButton`;
  - sự kiện `SelectedDateTimeChanged`, `DisplayDateTimeChanged`, `Confirmed`.
- **ListClock** (lớp cơ sở `ClockBase`):
  - `SelectedTime`, `DisplayTime`, `TimeFormat` (mặc định `HH:mm:ss`);
  - sự kiện `SelectedTimeChanged`, `Confirmed`.
- **Style** (khoá mới; khoá cũ `*BaseStyle` vẫn giữ):
  - `DefaultCalendarWithClockStyle` (gốc `CalendarWithClockBaseStyle`);
  - `DefaultListClockStyle` (gốc `ListClockBaseStyle`).
- **Thay đổi:** template tự viết thiếu `PART_*` không còn làm sập ứng dụng (trước ném `Exception()`).

## 4. FlipClock — đồng hồ lật

```xml
<ui:FlipClock />
```

- Hiện giờ hiện tại (`DisplayTime` do timer tự cập nhật).
- Tự chạy khi hiển thị và tự dừng khi bị ẩn.
- `NumberList` (chỉ đọc) gồm các chữ số đang hiện.
- **Style:** `DefaultFlipClockStyle`, `DefaultFlipNumberStyle`.

## 5. TimeBar

```xml
<ui:TimeBar SelectedTime="{Binding PlaybackTime}" TimeFormat="HH:mm:ss" ShowSpeStr="True" TimeChanged="OnTimeChanged" />
```

- **Thuộc tính:** `SelectedTime`, `TimeFormat`, `SpeStr` / `ShowSpeStr` (nhãn bước thời gian), `HotspotsBrush`.
- **Hotspots:** tập `Hotspots` chứa các khoảng thời gian được tô màu. Thêm bằng code: `timeBar.Hotspots.Add(new DateTimeRange(start, end))`.
- **Style:** `DefaultTimeBarStyle`.
- **Thay đổi:** `ComparerGenerator` nay dùng đúng bộ so sánh `DateTimes.TimeBar.DateTimeRangeComparer`. Trước đây nó trỏ nhầm bản cũ, khiến các khoảng hotspot chồng nhau bị mất. Lớp `Contellation.Custom.Controls.DateTimeRangeComparer` cũ thành `[Obsolete]`.
