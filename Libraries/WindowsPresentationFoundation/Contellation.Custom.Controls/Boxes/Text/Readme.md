# TextBox — ô nhập văn bản

**Contellation TextBox** (`ui:TextBox`) mở rộng ô nhập WPF: chữ gợi ý, biểu tượng, nút xóa và nhập theo mặt nạ.

Trong XAML luôn dùng tiền tố `ui:` để không nhầm với `System.Windows.Controls.TextBox`.

## Khai báo namespace

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

## Tính năng

- Chữ gợi ý và biểu tượng qua thuộc tính gắn `ui:Element.*` (xem [Element](../../Attachs/ReadMe.md))
- Nút xóa (`fa:Xmark`) chỉ hiện khi ô đang có focus, có chữ, và `ClearButtonEnabled="True"`
- Nhập theo mặt nạ (`Mask`, `PromptChar`, `Filter`)
- `Text` kế thừa từ WPF, mặc định binding hai chiều

## Bảng thuộc tính

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `ClearButtonEnabled` | `bool` | `true` | Cho phép hiện nút xóa khi đủ điều kiện. |
| `ShowClearButton` | `bool` (chỉ đọc từ ngoài) | `false` | Trạng thái hiện nút xóa; được cập nhật khi focus hoặc chữ đổi. |
| `IsTextSelectionEnabled` | `bool` | `false` | Chế độ chọn/sao chép (template gọn, luôn chỉ đọc). |
| `Mask` | `string` | `""` | Mặt nạ, ví dụ `(###) ### ####`. `#` là chỗ nhập. |
| `PromptChar` | `char` | `' '` (khoảng trắng) | Ký tự hiện ở vị trí chưa nhập (thường dùng `'_'`). |
| `Filter` | `TextBoxMaskedFilterType` | `Any` | Bộ lọc: `Any`, `Number`, `UNumber`, `Decimal`, `UDecimal`. |
| `TemplateButtonCommand` | `IRelayCommand` | gán trong hàm tạo | Lệnh nút trong template; tham số `"clear"` để xóa. Không gán từ XAML. |
| `ui:Element.Placeholder` | `string?` | `null` | Chữ gợi ý. |
| `ui:Element.PlaceholderEnabled` | `bool` | `false` | **Cần `True`** thì chữ gợi ý mới hiện. |
| `ui:Element.Icon` | `object?` | `null` | Kind, ví dụ `fa:User`. |
| `ui:Element.IconPlacement` | `HorizontalPlacement` | `Left` | `Left` hoặc `Right`. |
| `ui:Element.CornerRadius` | `CornerRadius` | style: `4` | Bo góc ô nhập. |

`Text`, `IsReadOnly`, `IsEnabled`, ... kế thừa từ WPF.

## Ví dụ

```xml
<!-- Cơ bản: gợi ý, biểu tượng trái, nút xóa -->
<ui:TextBox Width="320" Height="42"
            ui:Element.Placeholder="Nhập họ và tên..."
            ui:Element.PlaceholderEnabled="True"
            ui:Element.Icon="fa:User"
            ui:Element.IconPlacement="Left"
            ClearButtonEnabled="True" />

<!-- Biểu tượng bên phải -->
<ui:TextBox ui:Element.Placeholder="Tìm kiếm..."
            ui:Element.PlaceholderEnabled="True"
            ui:Element.Icon="fa:MagnifyingGlass"
            ui:Element.IconPlacement="Right" />

<!-- Số điện thoại -->
<ui:TextBox Mask="(###) ### ####" PromptChar="_"
            ui:Element.Placeholder="Số điện thoại"
            ui:Element.PlaceholderEnabled="True" />

<!-- CCCD -->
<ui:TextBox Mask="### ### ### ###" PromptChar="_" />

<!-- Ngày -->
<ui:TextBox Mask="##/##/####" PromptChar="_" />
```

## Chủ đề (Light / Dark / HighContrast)

Ô nhập dùng `DynamicResource` với khoá `ControlForeground`, `ControlForegroundSecondary` (chữ gợi ý, nút xóa), `ControlBackground`, `ControlBorderBrushStrong`, `ControlBorderBrushPointerOver`, `AccentBrush` (khi focus), `ControlDisabledBackground` / `ControlDisabledForeground`.

```csharp
ThemeManager.Apply(ApplicationTheme.Dark);
```

Màu prompt của mặt nạ theo khoá `MaskedPromptBrush` (alias của `ControlPlaceholderForeground`). Không còn thuộc tính `MaskedPromptBrush` trên chính TextBox.

## Chuyển từ glyph + FontFamilyIcon

Trước: `ui:Element.Icon="&#xE8BD;"` + `FontFamilyIcon`. Nay: `ui:Element.Icon="fa:User"`. Tên thuộc tính đúng là `Placeholder` (không phải `PlaceholderText`).

Xem [Element](../../Attachs/ReadMe.md) và [`Libraries/Icons/ReadMe.md`](../../../../../Icons/ReadMe.md).
