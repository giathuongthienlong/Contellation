# Thanh cuộn: ScrollBar, ScrollViewer, DynamicScrollBar, DynamicScrollViewer

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

| Control / khoá style | Dùng khi |
|---|---|
| `ui:PassiveScrollViewer` (style ngầm định `UiScrollViewer`) | ScrollViewer có thanh cuộn mảnh của thư viện; không "nuốt" cuộn chuột khi không cần cuộn. |
| `ui:DynamicScrollViewer` | Thanh cuộn chỉ hiện khi đang cuộn / rê chuột, tự ẩn sau `Timeout`. |
| `ui:DynamicScrollBar` | Thanh cuộn tự thu nhỏ khi không tương tác (dùng trong `DynamicScrollViewer`). |
| `Style="{StaticResource UiScrollViewer}"` | Cho `ScrollViewer` gốc của WPF. |
| `Style="{StaticResource UiScrollBar}"` | Cho `ScrollBar` gốc của WPF. |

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

- **API:** `ScrollBar` và `ScrollViewer` gốc của WPF **không còn** tự nhận style thư viện (tránh đổi giao diện toàn ứng dụng ngoài ý muốn). Gán `UiScrollBar` / `UiScrollViewer` hoặc dùng `ui:PassiveScrollViewer` / `ui:DynamicScrollViewer`.
- Sửa: nút mũi tên xuống của ScrollBar hiện mũi tên **lên**; glyph của DynamicScrollBar không có FontFamily (hiện ô vuông). Nay dùng `icons:Icon` (`fa:CaretUp/Down/Left/Right`).
- Sửa đường dẫn merge; bỏ `OverridesDefaultStyle` trong style mặc định; thêm `DefaultStyleKey` cho `DynamicScrollBar` / `DynamicScrollViewer`; bổ sung các khoá màu còn thiếu trong `Generic/Color.xaml`.
