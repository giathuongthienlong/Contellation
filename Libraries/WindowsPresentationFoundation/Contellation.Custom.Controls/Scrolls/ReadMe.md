# Thanh cuộn: ScrollBar, ScrollViewer, DynamicScrollBar, DynamicScrollViewer, ui:ScrollViewer

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

| Control / khoá style | Dùng khi |
|---|---|
| `ui:ScrollViewer` (style `DefaultUiScrollViewerStyle`) | ScrollViewer của thư viện. Có thêm `CanMouseWheel` và hai thuộc tính gắn `IsInertiaEnabled` (cuộn có quán tính, mượt) và `IsPenetrating` (chuyển cuộn chuột lên ScrollViewer cha). |
| `ui:PassiveScrollViewer` (style `DefaultPassiveScrollViewerStyle`, gốc `UiScrollViewer`) | ScrollViewer có thanh cuộn mảnh của thư viện; không "nuốt" cuộn chuột khi không cần cuộn. |
| `ui:DynamicScrollViewer` | Thanh cuộn chỉ hiện khi đang cuộn / rê chuột, tự ẩn sau `Timeout`. |
| `ui:DynamicScrollBar` | Thanh cuộn tự thu nhỏ khi không tương tác (dùng trong `DynamicScrollViewer`). |
| `Style="{StaticResource UiScrollViewer}"` | Cho `ScrollViewer` gốc của WPF. |
| `Style="{StaticResource UiScrollBar}"` | Cho `ScrollBar` gốc của WPF. |

## ui:ScrollViewer

```xml
<ui:ScrollViewer IsInertiaEnabled="True" Height="300">
    <StackPanel> ... </StackPanel>
</ui:ScrollViewer>

<!-- Gắn cho ScrollViewer gốc hoặc ScrollViewer trong template khác -->
<ScrollViewer ui:ScrollViewer.IsInertiaEnabled="True" Style="{StaticResource UiScrollViewer}" />
```

| Thuộc tính | Kiểu | Mô tả |
|---|---|---|
| `CanMouseWheel` | `bool` | Cho phép cuộn bằng con lăn. |
| `IsInertiaEnabled` (gắn) | `bool` | Cuộn có quán tính (hoạt ảnh). |
| `IsPenetrating` (gắn) | `bool` | Không giữ sự kiện con lăn, để ScrollViewer cha cuộn. |

Lưu ý cho code **trong** thư viện: lớp này trùng tên với `System.Windows.Controls.ScrollViewer`. Trong namespace `Contellation.Custom.Controls`, tên ngắn `ScrollViewer` trỏ tới lớp của thư viện, nên khi cần lớp gốc phải viết đầy đủ (xem `CODING_CONVENTIONS.md`).

## DynamicScrollViewer

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `IsScrollingVertically` / `IsScrollingHorizontally` | `bool` | `false` | Đang cuộn theo chiều dọc / ngang (template dùng để hiện thanh cuộn). |
| `MinimalChange` | `double` | `40` | Độ dịch chuyển tối thiểu để tính là "đang cuộn". |
| `Timeout` | `int` (ms) | `1200` | Sau bao lâu không cuộn thì ẩn thanh cuộn. |

## DynamicScrollBar

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `IsScrolling` | `bool` | `false` | Đang cuộn. |
| `IsInteracted` | `bool` | `false` | Đang cuộn hoặc rê chuột (thanh mở rộng). |
| `Timeout` | `int` (ms) | `1000` | Thời gian chờ trước khi thu nhỏ. |

```xml
<ui:DynamicScrollViewer Height="300">
    <ItemsControl ItemsSource="{Binding Items}" />
</ui:DynamicScrollViewer>

<ScrollViewer Style="{StaticResource UiScrollViewer}">...</ScrollViewer>
```

## Thay đổi so với commit gốc

- **Đợt rà soát controls:**
  - `ui:ScrollViewer` trước không có style nào, nên hiện giao diện ScrollViewer mặc định của Windows. Nay có `DefaultUiScrollViewerStyle` (gốc `UiScrollViewer`).
  - Lớp mới làm DataGrid, ComboBox và VirtualizingWrapPanel bắt nhầm ScrollViewer (lỗi build, và DataGrid không cuộn lên đầu được). Đã sửa bằng cách ghi rõ `System.Windows.Controls.ScrollViewer`.
  - Thêm khoá `DefaultPassiveScrollViewerStyle`, `DefaultDynamicScrollViewerStyle`, `DefaultDynamicScrollBarStyle`. Khoá cũ `UiDynamicScrollViewer`, `UiDynamicScrollBar` vẫn giữ.

- **API:** `ScrollBar` và `ScrollViewer` gốc của WPF **không còn** tự nhận style thư viện (tránh đổi giao diện toàn ứng dụng ngoài ý muốn). Gán `UiScrollBar` / `UiScrollViewer` hoặc dùng `ui:PassiveScrollViewer` / `ui:DynamicScrollViewer`.
- Sửa: nút mũi tên xuống của ScrollBar hiện mũi tên **lên**; glyph của DynamicScrollBar không có FontFamily (hiện ô vuông). Nay dùng `icons:Icon` (`fa:CaretUp/Down/Left/Right`).
- Sửa đường dẫn merge; bỏ `OverridesDefaultStyle` trong style mặc định; thêm `DefaultStyleKey` cho `DynamicScrollBar` / `DynamicScrollViewer`; bổ sung các khoá màu còn thiếu trong `Generic/Color.xaml`.
