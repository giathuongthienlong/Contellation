# CheckBox — ô đánh dấu với biểu tượng tuỳ chỉnh

`ui:CheckBox` kế thừa `System.Windows.Controls.CheckBox`, giữ nguyên giao diện của commit gốc (ô vuông 22px, nền xanh nhạt khi chọn) và cho phép **đổi biểu tượng theo từng trạng thái** `IsChecked = true / false / null`.

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

Biểu tượng là Kind của `Contellation.Icons` (`fa:...`, `mdi:...`, `fluent-regular:...`), xem [`Libraries/Icons/ReadMe.md`](../../../../Icons/ReadMe.md).

## Thuộc tính

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `CheckedIcon` | `object?` | `fa:Check` | Biểu tượng khi `IsChecked = true`. |
| `UncheckedIcon` | `object?` | `null` (không có) | Biểu tượng khi `IsChecked = false`. |
| `IndeterminateIcon` | `object?` | `fa:Minus` | Biểu tượng khi `IsChecked = null` (cần `IsThreeState="True"` để người dùng bấm ra trạng thái này). |
| `CurrentIcon` | `object?` (chỉ đọc) | | Biểu tượng đang hiển thị theo trạng thái hiện tại. |
| `IconSize` | `double` | `14` | Cỡ biểu tượng. |
| `IconForeground` | `Brush?` | màu chữ đậm của giao diện | Màu biểu tượng. |
| `CheckedBackground` | `Brush?` | màu xanh nhạt của commit gốc | Nền ô khi đã chọn / chưa xác định. |
| `BoxSize` | `double` | `22` | Kích thước ô vuông. |

## Ví dụ

```xml
<!-- Mặc định: ✓ / trống / − -->
<ui:CheckBox Content="Ghi nhớ đăng nhập" IsChecked="{Binding RememberMe}" />

<!-- Ba trạng thái với biểu tượng riêng -->
<ui:CheckBox Content="Duyệt" IsThreeState="True" IsChecked="{Binding Approved}"
             CheckedIcon="fa:CircleCheck"
             UncheckedIcon="fa:Xmark"
             IndeterminateIcon="fa:Question"
             IconSize="13" />

<!-- Dạng ngôi sao (yêu thích) -->
<ui:CheckBox CheckedIcon="fa:Star" UncheckedIcon="fa:Star" IconForeground="Goldenrod"
             CheckedBackground="Transparent" BorderThickness="0" />
```

Đổi biểu tượng trong code: `myCheckBox.CheckedIcon = "fa:Heart";`.

## Thay đổi so với commit gốc

- `CheckBox` gốc của WPF **không còn** tự nhận style thư viện (quy ước mục 2.4 [ReadMe tổng](../../ReadMe.md)); dùng `ui:CheckBox`, hoặc gán `Style="{StaticResource DefaultCheckBoxStyle}"` cho CheckBox gốc.
- Sửa lỗi: biểu tượng trạng thái `null` (dấu −) trước đây trùng màu nền nên không nhìn thấy.
- Sửa đường dẫn merge `Generics/Styles.xaml` (không tồn tại) → `Generic/Style.xaml`.
- Glyph FontAwesome dạng ký tự đã chuyển sang `icons:Icon`.
- Rê chuột khi chưa chọn: nền đổi theo khoá chủ đề `ControlHighlightBackground` (trước là màu tối `#212D3B`, lệch với giao diện sáng).

## Style có khoá

| Khoá | Dùng cho |
|---|---|
| `DefaultCheckBoxStyle` | CheckBox gốc của WPF |
| `DefaultUiCheckBoxStyle` | Style mặc định của `ui:CheckBox` (để `BasedOn`) |
