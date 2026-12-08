# Element — thuộc tính gắn dùng chung

`Element` là tập thuộc tính gắn (attached properties) dùng cho các ô nhập và nút của Contellation: chữ gợi ý, biểu tượng, vị trí biểu tượng, góc bo, trạng thái chỉ đọc, và đồng bộ mục đã chọn của DataGrid.

Không cần tạo sẵn một đối tượng `Element`. Trong XAML hãy viết trực tiếp trên control đích.

## Khai báo namespace

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

`Contellation.Custom` đã tham chiếu `Contellation.Icons.Wpf`, nên dùng được chuỗi Kind (`fa:User`, `mdi:Account`, ...) ngay. Chi tiết các bộ biểu tượng: [`Libraries/Icons/ReadMe.md`](../../../../Icons/ReadMe.md).

## Bảng thuộc tính

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `Placeholder` | `string?` | `null` | Chữ gợi ý khi ô trống. Kế thừa xuống cây visual. |
| `PlaceholderEnabled` | `bool` | `false` | Bật hiện chữ gợi ý. Template ẩn ô gợi ý khi `false`, nên cần gán `True` kèm `Placeholder`. |
| `Icon` | `object?` | `null` | Biểu tượng. Nên dùng chuỗi Kind, enum hoặc `IconGlyph`. |
| `IconPlacement` | `HorizontalPlacement` | `Left` | `Left` hoặc `Right`. |
| `FontFamilyIcon` | `FontFamily` | `null` | Font đi kèm khi `Icon` vẫn là ký tự glyph (tương thích ngược). Với Kind mới thì không cần. |
| `CornerRadius` | `CornerRadius` | `0,0,0,0` | Bán kính bo góc. |
| `IsReadOnly` | `bool` | `false` | Đánh dấu chỉ đọc (thuộc tính gắn, khác `TextBox.IsReadOnly` của WPF). |
| `SelectedItems` | `IList` | `null` | Đồng bộ với `DataGrid.SelectedItems` (chỉ có hiệu lực khi gắn trên DataGrid). |

Trong C# dùng `Element.SetIcon(textBox, "fa:User")` / `Element.GetPlaceholder(textBox)`.

## Giá trị `Icon` nên dùng

```xml
<!-- Chuỗi Kind (khuyến nghị) -->
<ui:TextBox ui:Element.Icon="fa:User" />
<ui:Button Content="Tài khoản" ui:Element.Icon="mdi:Account" />

<!-- Enum -->
<ui:Button ui:Element.Icon="{x:Static icons:FontAwesomeIcon.FloppyDisk}" />
```

`xmlns:icons="http://schemas.contellation.com/icons"`

Cũng nhận `IconGlyph` từ mã. Template của **TextBox** và **Button** vẽ bằng `<icons:Icon Kind="..."/>`.

## Ví dụ

```xml
<!-- Chữ gợi ý + biểu tượng bên trái + nút xóa (TextBox) -->
<ui:TextBox Width="320"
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

<!-- Nút chỉ có biểu tượng (không Content) -->
<ui:Button ui:Element.Icon="fa:Gear" ToolTip="Cài đặt" />
```

## Chủ đề (Light / Dark / HighContrast)

Màu chữ và biểu tượng đi theo control cha (`Foreground` dùng `DynamicResource` với khoá chủ đề, ví dụ `ControlForeground`, `ControlForegroundSecondary`). Đổi chủ đề:

```csharp
ThemeManager.Apply(ApplicationTheme.Dark); // hoặc HighContrast; ThemeManager.Toggle() đổi Light ↔ Dark
```

Biểu tượng Kind tự lấy màu chữ của cha, nên đổi theo chủ đề mà không cần gán màu riêng.

## Chuyển từ glyph + FontFamilyIcon

Trước đây:

```xml
<ui:TextBox ui:Element.Icon="&#xf007;"
            ui:Element.FontFamilyIcon="{StaticResource FontAwesome_Regular}" />
```

Nay (TextBox, Button):

```xml
<ui:TextBox ui:Element.Icon="fa:User" />
```

Không cần `FontFamilyIcon`. NumberBox và PasswordBox vẫn còn template `ContentPresenter` + `FontFamilyIcon`; cách cũ vẫn chạy ở các control đó, và có thể đổi sang Kind khi template được cập nhật. `CalendarDatePicker` dùng template của `ui:Button` nên **phải** dùng Kind (mặc định `far:CalendarDays`; ký tự glyph cũ không hiện).

Xem thêm: [TextBox](../Boxes/Text/Readme.md), [Button](../Buttons/Normal/ReadMe.md), [TitleBar](../Bars/TitleBars/ReadMe.md).
