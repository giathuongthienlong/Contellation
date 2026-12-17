# DropDownButton — nút có menu xổ xuống

`ui:DropDownButton` kế thừa `ui:Button` (nên có `Appearance`, `ui:Element.Icon`...) và mở một `ContextMenu` ngay dưới nút khi bấm.

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `Flyout` | `object?` | `null` | Menu xổ xuống — dùng `ContextMenu`. DataContext của menu lấy theo nút, nên `{Binding ...}` trong `MenuItem` trỏ về ViewModel của nút. |
| `DropDownIcon` | `object?` | `fa:ChevronDown` | Mũi tên cuối nút (xoay 180° khi mở). `{x:Null}` để ẩn. |
| `IsDropDownOpen` | `bool` | `false` | Hai chiều: menu đang mở; gán `true` để mở bằng code/binding. |

Bấm lần nữa khi menu đang mở thì đóng menu (không mở lại ngay).

```xml
<ui:DropDownButton Content="Xuất file" ui:Element.Icon="fa:FileExport" Appearance="Secondary">
    <ui:DropDownButton.Flyout>
        <ContextMenu>
            <MenuItem Header="Excel" Command="{Binding ExportExcelCommand}" />
            <MenuItem Header="PDF" Command="{Binding ExportPdfCommand}" />
        </ContextMenu>
    </ui:DropDownButton.Flyout>
</ui:DropDownButton>
```

## Thay đổi so với commit gốc

- Commit gốc **không build được**: `DropDownButton.xaml` dùng tiền tố `controls:` chưa khai báo (MC3071) và template bind vào thuộc tính không tồn tại. Đã viết lại: style dựa trên `DefaultUiButtonStyle` + mũi tên `icons:Icon`.
- Thêm `DropDownIcon`, `IsDropDownOpen`; gỡ handler khi đổi `Flyout`; truyền DataContext cho menu.
