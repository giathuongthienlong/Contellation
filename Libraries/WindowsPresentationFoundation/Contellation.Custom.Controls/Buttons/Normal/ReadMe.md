# Button — nút bấm

**Contellation Button** (`ui:Button`) hỗ trợ nhiều kiểu `Appearance`, biểu tượng qua `ui:Element.Icon`, và vai trò nút trên thanh tiêu đề (`TypeAction`).

Trong XAML luôn dùng tiền tố `ui:` để không nhầm với `System.Windows.Controls.Button`.

## Khai báo namespace

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

## Tính năng

- `Appearance`: Primary, Secondary, Info, Dark, Light, Danger, Success, Caution, Transparent
- Biểu tượng Kind: `ui:Element.Icon="fa:FloppyDisk"` (xem [Element](../../Attachs/ReadMe.md))
- Nút chỉ có biểu tượng (không cần `Content`)
- Nút thanh tiêu đề: Minimize, Maximize, Restore, Close, Help — tự gán Kind, không dùng chữ `"O"` / `"X"`
- Bo góc, trạng thái rê chuột và nhấn

## Bảng thuộc tính

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `Appearance` | `ControlAppearance` | DP: `Primary`; style ngầm định: `Secondary` | Kiểu màu. |
| `MouseOverBackground` | `Brush?` | metadata nền Border | Nền khi rê chuột (style theo Appearance thường ghi đè). |
| `MouseOverBorderBrush` | `Brush?` | metadata viền Border | Viền khi rê chuột. |
| `PressedBackground` | `Brush?` | metadata nền Border | Nền khi nhấn. |
| `PressedBorderBrush` | `Brush?` | metadata viền Border | Viền khi nhấn. |
| `PressedForeground` | `Brush?` | `SystemColors.ControlTextBrush` | Màu chữ khi nhấn. |
| `CornerRadius` | `CornerRadius` | `0`; style thường gán khoá chủ đề | Bo góc. |
| `ButtonsBackground` | `Brush` | `SystemColors.ControlBrush` | Nền nhóm nút (kế thừa, phục vụ TitleBar). |
| `ButtonsForeground` | `Brush?` | `SystemColors.ControlTextBrush` | Màu chữ nút tiêu đề khi không rê chuột. |
| `MouseOverButtonsForeground` | `Brush?` | `null`; template tiêu đề gán `ControlForegroundSecondary` | Màu chữ nút tiêu đề khi rê chuột. |
| `RenderButtonsForeground` | `Brush?` | `SystemColors.ControlTextBrush` | Màu đang vẽ (chuyển khi rê chuột). |
| `TypeAction` | `ButtonAction` | `Unknown` | Vai trò trên TitleBar. |
| `IsHovered` | `bool` (chỉ đọc) | `false` | Đang rê chuột (hook HWND / `Hover()`). |
| `ui:Element.Icon` | `object?` | `null` | Kind, ví dụ `fa:FloppyDisk`. |

## Ví dụ

```xml
<!-- Nút có chữ và biểu tượng -->
<ui:Button Content="Lưu" ui:Element.Icon="fa:FloppyDisk" Appearance="Primary" />

<!-- Nút chỉ có biểu tượng -->
<ui:Button ui:Element.Icon="fa:Gear" ToolTip="Cài đặt" />

<!-- Các kiểu Appearance -->
<ui:Button Content="Xóa" Appearance="Danger" ui:Element.Icon="fa:Trash" />
<ui:Button Content="Xong" Appearance="Success" />
```

### Nút thanh tiêu đề

Không cần gán `Content` hay `Icon` thủ công. Gán `TypeAction` là đủ:

| `TypeAction` | Biểu tượng Kind |
|---|---|
| `Help` | `fa:CircleQuestion` |
| `Minimize` | `fa:WindowMinimize` |
| `Maximize` | `fa:WindowMaximize` |
| `Restore` | `fa:WindowRestore` |
| `Close` | `fa:Xmark` (nền rê chuột dùng `DangerBrush`) |

Thường dùng trong template của [TitleBar](../../Bars/TitleBars/ReadMe.md), không tự đặt trong trang.

## Chủ đề (Light / Dark / HighContrast)

Nền, chữ và viền của các kiểu Secondary / trạng thái chung đi theo khoá `ControlBackground`, `ControlForeground`, `ControlForegroundSecondary`. Nút xóa trong ô nhập cũng dùng các khoá này (hover đổi sang `AccentBrush`).

Một số kiểu `Appearance` (Primary, một phần viền) vẫn dùng khoá palette cố định (`Col_*`) và **không** đổi theo chủ đề.

```csharp
ThemeManager.Apply(ApplicationTheme.Dark);
```

## Chuyển từ glyph + FontFamilyIcon

Trước: `Content` là chữ `"O"` / `"X"`, hoặc `ui:Element.Icon` là mã glyph + `FontFamilyIcon`. Nay: `ui:Element.Icon="fa:FloppyDisk"`; nút tiêu đề tự chọn Kind theo `TypeAction`.

Xem [`Libraries/Icons/ReadMe.md`](../../../../../Icons/ReadMe.md).
