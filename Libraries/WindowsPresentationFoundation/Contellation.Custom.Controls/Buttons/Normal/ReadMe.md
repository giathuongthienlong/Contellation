# Button - Contellation Custom Controls

**Contellation Button** là control Button được tùy chỉnh mạnh mẽ, hỗ trợ nhiều kiểu Appearance, TitleBar buttons và Icon.

---

## Tính năng nổi bật

- Hỗ trợ nhiều **Appearance** (Primary, Secondary, Danger, Success, Info, Caution, Dark, Light, Transparent)
- Hỗ trợ **TitleBar Button** (Close, Minimize, Maximize, Restore)
- CornerRadius linh hoạt
- Hỗ trợ Icon qua `ui:Element.Icon` (chuỗi Kind của Contellation.Icons, ví dụ `fa:FloppyDisk`)
- Trạng thái hover & pressed mượt mà
- Dễ sử dụng với MVVM

---

## Cách sử dụng

### Khai báo namespace

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

### Ví dụ

```xml
<ui:Button Content="Lưu" ui:Element.Icon="fa:FloppyDisk" Appearance="Primary" />
```

Nút trên thanh tiêu đề (`TypeAction` = Minimize / Maximize / Restore / Close / Help) tự dùng biểu tượng Kind tương ứng; không cần gán chữ "O"/"X" thủ công.
