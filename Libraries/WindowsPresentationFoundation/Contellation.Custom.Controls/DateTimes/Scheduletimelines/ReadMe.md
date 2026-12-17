# Scheduletimeline (thước thời gian + TimeBar tích hợp)

`ui:Scheduletimeline` vẽ lịch công việc theo dòng thời gian (nhiều dòng `TimelinerItem`, mỗi dòng nhiều `TimelinerJob`).

Bản viết lại tập trung vào hai việc: **chạy mượt hơn** và **đưa TimeBar vào trong thước thời gian**.

```
┌──────────────┬───────────────────────────────────────────────────────┬─┐
│ 2026-12-16 … │        2026.12.16         │        2026.12.17         │ │  ← mốc chính (nhãn dính vào phần đang thấy)
│              │ 06   08   10   12   14   ▲ 18   20   22   00   02  … │ │  ← mốc phụ; ▲ = SelectedTime (giữa vùng nhìn)
│              │ ▁▁▃▃▃▁▁▁[████vùng nhìn████]▁▁▃▃▁▁▁▁▁▁▁▁▃▃▃▃▁▁▁▁▁▁▁ │ │  ← TimeBar tích hợp: dải tổng quan + khung vùng nhìn
├──────────────┼───────────────────────────────────────────────────────┼─┤
│       Máy 01 │   [Ca sáng ███████]   ┆   [Bảo trì ▒▒▒]               │▲│
│       Máy 02 │ <-[Ca đêm ████████]   ┆          I Kiểm tra           │█│  ← cuộn dọc dùng chung cho tên dòng và dữ liệu
└──────────────┴───────────────────────────────────────────────────────┴─┘
                                       ┆ = SelectedTime, vạch đỏ = Now
```

## Khai báo

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

Style: `DateTimes/Scheduletimelines/Scheduletimeline.xaml` (đã merge trong `Generic/Contellation.xaml`). Khoá `DefaultScheduletimelineStyle` (mới), gốc là `SchedulesTimeLineStyle` (giữ nguyên).

## Thao tác

| Thao tác | Kết quả |
|---|---|
| Kéo ngang trên lịch hoặc thước | Cuộn thời gian (kéo dọc trên lịch: cuộn dòng). |
| Lăn chuột trên lịch/thước | Zoom quanh vị trí chuột (`Ctrl` = nhanh hơn). |
| `Shift` + lăn, hoặc lăn trên cột tên / thanh cuộn | Cuộn dòng. |
| Bấm trên thước (không kéo) | Đưa thời điểm đó về giữa (`SelectedTime`). |
| Bấm / kéo trên dải tổng quan (đáy thước) | Nhảy vùng nhìn tới vị trí đó – như TimeBar cũ. |
| Bấm vào công việc | Sự kiện `JobClick` + popup thông tin (tắt được). Trỏ chuột vào công việc: viền nổi + con trỏ bàn tay. |
| Bàn phím (sau khi bấm vào lịch) | `←`/`→` cuộn 10% (`Ctrl` 50%), `+`/`-` zoom, `Home` về `Now`, `↑`/`↓`/`PageUp`/`PageDown` cuộn dòng. |

## Thuộc tính

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `Data` | `TimelinerData` | `null` | `Items` (dòng) → `Jobs` (`Name`, `Begin`, `End`, `Color`, `TextUp`, `TextDown`, `TextRight`, `IsStripedColor`, `CustomObject`). Sửa danh sách tại chỗ thì gọi `Refresh()`. |
| `LeftEdge` / `RightEdge` | `DateTime` | Now ± 10 phút | Vùng nhìn. Kéo/zoom dùng `SetCurrentValue` nên binding không bị mất; muốn ViewModel nhận lại thì `Mode=TwoWay`. |
| `SelectedTime` | `DateTime` | giữa vùng nhìn | Hai chiều mặc định. Gán → cuộn để thời điểm đó nằm giữa. |
| `Now` | `DateTime` | lúc tạo control | Vạch "bây giờ" (bind vào đồng hồ của ứng dụng). |
| `TrackNow` | `bool` | `false` | Vùng nhìn trôi theo `Now`. |
| `ShowTimeBar` | `bool` | `true` | Hiện TimeBar tích hợp (vạch/tam giác `SelectedTime` + dải tổng quan). |
| `MinVisibleSpan` / `MaxVisibleSpan` | `TimeSpan` | 2 giây / 100 năm | Giới hạn zoom. |
| `ShowJobPopup` | `bool` | `true` | Mở popup khi bấm công việc. |
| `DataTemplatePopup` | `DataTemplate` | `ScheduletimelineJobPopupTemplate` | Nội dung popup (DataContext = `TimelinerJob`). |
| `GridLineBrush` / `NowLineBrush` / `SelectionBrush` | `Brush` | `C_SeparatorBrush` / `C_ErrorBrush` / `C_AccentBrush` | Màu lưới, vạch Now, vạch chọn + dải tổng quan + viền khi trỏ chuột. |
| `Foreground`, `FontFamily`, `FontSize`... | | theo chủ đề | Chữ trên thước, tên dòng, tên công việc. |

Sự kiện: `SelectedTimeChanged` (`RoutedPropertyChangedEventHandler<DateTime>`), `JobClick` (`TimelinerJobEventArgs`: `Job`, `Item`, `SuppressPopup`).

Phương thức: `Refresh()`, `ScrollTo(DateTime)`, `GoToNow()`, `ZoomTo(begin, end)`, `ZoomIn()`, `ZoomOut()`, `ZoomToFit()`.
(`RedrawGrid()`, `RedrawData()`, `RedrawNowMarker()` vẫn còn để tương thích.)

## Ví dụ

```xml
<ui:Scheduletimeline x:Name="Timeline" Height="320"
                     Data="{Binding TimelineData}"
                     Now="{Binding Clock}"
                     SelectedTime="{Binding FocusTime}"
                     JobClick="OnJobClick" />

<Button Content="Hôm nay" Click="OnToday" />
```

```csharp
TimelineData = new TimelinerData   // thuộc tính của ViewModel
{
    Items =
    {
        new TimelinerItem
        {
            Name = "Máy 01", Description = "Dây chuyền A",
            Jobs =
            {
                new TimelinerJob { Name = "Ca sáng", Begin = DateTime.Today.AddHours(6), End = DateTime.Today.AddHours(14) },
                new TimelinerJob { Name = "Bảo trì", Begin = DateTime.Today.AddHours(15), End = DateTime.Today.AddHours(17), IsStripedColor = true },
            }
        }
    }
};

void OnToday(object sender, RoutedEventArgs e) => Timeline.GoToNow();

void OnJobClick(object sender, TimelinerJobEventArgs e)
{
    // e.SuppressPopup = true;   // tự mở cửa sổ chi tiết thay cho popup
    Debug.WriteLine($"{e.Item?.Name}: {e.Job.Name}");
}

// Sửa danh sách tại chỗ → báo control dựng lại
Timeline.Data.Items[0].Jobs.Add(new TimelinerJob { ... });
Timeline.Refresh();      // Timeline ở đây là x:Name của control
Timeline.ZoomToFit();
```

## Vì sao bản cũ lag và đã sửa gì

| Nguyên nhân | Cách sửa |
|---|---|
| Mỗi lần kéo/lăn gọi `RedrawGrid()` **3 lần** (gán `LeftEdge` → vẽ, gán `RightEdge` → vẽ, rồi gọi thêm). | Gán hai mép theo lô (`ZoomTo`/nội bộ `SetVisibleRange`) → một lần cập nhật; vẽ lại bằng `InvalidateVisual` (WPF gộp tối đa 1 lần/khung hình). |
| Mỗi lần vẽ **xoá và tạo lại** toàn bộ `Border`/`TextBlock`/`Line`/`Path` cho mọi vạch thước, đường lưới và **mọi công việc của mọi dòng**, kể cả dòng đã cuộn khuất; gắn lại lambda chuột, `Clone()` brush, `Geometry.Parse`. | Thước, lưới, công việc, tên dòng vẽ bằng `OnRender` (không có UIElement con). Chỉ vẽ dòng đang thấy và công việc giao vùng nhìn (tìm nhị phân). Brush/Pen đóng băng, `FormattedText` và vạch thước được đệm. |
| Đo chữ bằng `TextBlock.Measure()` trong vòng lặp. | `FormattedText` đệm theo chuỗi; kích thước dòng tính một lần khi dữ liệu đổi. |
| **Treo** khi zoom dưới vài giây hoặc rất xa (`Mode.Minimum`/`Maximum` → bước 0 → vòng lặp vô tận). | Chỉ dùng `Seconds..Year`, bước "đẹp" theo lịch (1/2/5/10/15/30…), kẹp `MinVisibleSpan`/`MaxVisibleSpan`. |
| `TimeBar` là control riêng nằm dưới lịch, đồng bộ qua binding hai chiều → mỗi lần kéo thêm một chuỗi cập nhật + hoạt ảnh. | TimeBar tích hợp vào thước, cùng nguồn `LeftEdge`/`RightEdge` → luôn khớp, không binding. |
| Hai `ScrollViewer` (tên dòng và dữ liệu) không cuộn cùng nhau. | Một thanh cuộn dọc dùng chung. |

## Thay đổi phá vỡ tương thích (breaking)

- Template mới: part cũ `grid_Timeline`, `grid_MainGrid`, `stackPanel_Threads`, `stackPanel_MainData`, `scrollViewer_MainData`, `PART_TimeBar` **không còn**. Template tuỳ biến cũ sẽ không vẽ gì → chép template mới (`SchedulesTimeLineStyle`) rồi sửa. Part mới: `PART_Ruler`, `PART_Surface`, `PART_RowHeaders`, `PART_VerticalScrollBar`; `popup_info`/`cc_info` giữ nguyên.
- `ShowTimeBar` nay bật/tắt TimeBar **tích hợp trong thước** (không còn control `ui:TimeBar` bên dưới, không còn `Hotspots` của TimeBar đó).
- Bấm vào công việc: popup mở khi **nhả chuột mà không kéo** (trước mở ngay khi nhấn và chiếm chuột).
- Dữ liệu được đệm: sửa `Items`/`Jobs` tại chỗ phải gọi `Refresh()` (trước được vẽ lại ở lần kéo kế tiếp); gán `Data` mới thì tự làm mới.
- Zoom bị giới hạn bởi `MinVisibleSpan` (2 giây) / `MaxVisibleSpan` (100 năm).

## `ui:TimeBar` dùng riêng

`ui:TimeBar` vẫn còn là control độc lập (không đổi) cho chỗ cần thanh chọn thời gian riêng:

```xml
<ui:TimeBar Height="60" SelectedTime="{Binding Moment, Mode=TwoWay}" ShowSpeStr="True" />
```
