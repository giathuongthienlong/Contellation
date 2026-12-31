# PasswordBox — ô nhập mật khẩu

**Contellation PasswordBox** (`ui:PasswordBox`) kế thừa `ui:TextBox`: che ký tự, nút hiện/ẩn mật khẩu (con mắt), nút xóa, chữ gợi ý và biểu tượng. Dùng **cùng cách** với TextBox: `ui:Element.Icon`, `ui:Element.IconPlacement`, `ui:Element.Placeholder`, `ui:Element.PlaceholderEnabled`, `ClearButtonEnabled`. Xem [TextBox](../Text/Readme.md) và [Element](../../Attachs/ReadMe.md).

## Khai báo namespace

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

## Cách hoạt động

- `Text` chỉ chứa chuỗi ký tự che (`PasswordChar`). Mật khẩu thật nằm ở **`Password`** (binding hai chiều mặc định).
- Chữ gợi ý (`Placeholder`) hiện khi chưa nhập gì và ẩn ngay khi có ký tự (kể cả khi đang che).
- Nút con mắt: `fa:Eye` khi đang che, `fa:EyeSlash` khi đang hiện. Bấm để đổi, ô giữ focus và con trỏ ở cuối.
- Gõ ở giữa chuỗi vẫn đúng vị trí (con trỏ không nhảy về đầu). Hoàn tác (Ctrl+Z) bị tắt vì `Text` chỉ là chuỗi che.

> **Lưu ý bảo mật:** `Password` là `string` thường (khác `System.Windows.Controls.PasswordBox` gốc). Mật khẩu tồn tại trong bộ nhớ và trong ViewModel được bind. Đổi lại ta có binding hai chiều dễ dùng. Hãy xoá `Password` ngay sau khi xác thực xong, và không ghi log giá trị này.

## Bảng thuộc tính

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `Password` | `string` | `""` | Mật khẩu thật. Binding hai chiều. |
| `PasswordChar` | `char` | `●` | Ký tự che. |
| `IsPasswordRevealed` | `bool` | `false` | Đang hiện mật khẩu. **Nay có thể đặt/bind trực tiếp** (trước đây chỉ có setter private), ví dụ gắn với một CheckBox "Hiện mật khẩu". |
| `RevealButtonEnabled` | `bool` | `true` | Hiện nút con mắt. |
| `ClearButtonEnabled` | `bool` | `true` | Nút xóa (hiện khi có focus và đã có mật khẩu). |
| `ui:Element.Placeholder` / `PlaceholderEnabled` | `string?` / `bool` | `null` / `false` | Chữ gợi ý. **Cần `PlaceholderEnabled="True"`**. Trước đây PasswordBox không hiện chữ gợi ý. |
| `ui:Element.Icon` / `IconPlacement` | `object?` / `Left`,`Right` | `null` / `Left` | Biểu tượng Kind, ví dụ `fa:Lock`; trái hoặc phải. Nay hỗ trợ `Right` và Kind (không còn glyph). |

## Sự kiện và lệnh

| Thành phần | Mô tả |
|---|---|
| `PasswordChanged` | Phát khi `Password` đổi do người dùng gõ/dán/xóa. |
| `ToggleRevealCommand` | `RoutedCommand` đổi hiện/ẩn (nút con mắt dùng lệnh này). |
| `ToggleReveal()` | Đổi hiện/ẩn từ code. |

## Ví dụ

```xml
<!-- Cơ bản, binding hai chiều -->
<ui:PasswordBox Password="{Binding MatKhau, Mode=TwoWay}" Width="280" />

<!-- Có biểu tượng khóa và chữ gợi ý -->
<ui:PasswordBox Password="{Binding MatKhau}"
                ui:Element.Icon="fa:Lock"
                ui:Element.Placeholder="Nhập mật khẩu..."
                ui:Element.PlaceholderEnabled="True" />

<!-- Biểu tượng bên phải, không nút con mắt -->
<ui:PasswordBox Password="{Binding MatKhau}"
                ui:Element.Icon="fa:Key" ui:Element.IconPlacement="Right"
                RevealButtonEnabled="False" />

<!-- Hiện/ẩn bằng CheckBox bên ngoài -->
<StackPanel>
    <ui:PasswordBox x:Name="pwd" RevealButtonEnabled="False"
                    IsPasswordRevealed="{Binding IsChecked, ElementName=chkShow}" />
    <CheckBox x:Name="chkShow" Content="Hiện mật khẩu" />
</StackPanel>
```

## Lưu ý

- Nút con mắt dùng `Contellation.Icons` qua `RevealIconConverter` (nay trả về chuỗi Kind `fa:Eye` / `fa:EyeSlash`, không còn emoji).
- Style mặc định kế thừa `DefaultTextBoxBaseStyle` (không có `OverridesDefaultStyle`, xem [ReadMe tổng](../../ReadMe.md)).

## Thay đổi

- **Sửa lỗi không hiện ký tự mật khẩu:** PART_ContentHost dùng PassiveScrollViewer với DefaultTextBoxScrollViewerStyle giống ui:TextBox. Padding chỉ áp dụng một lần ở Grid ngoài, nên ký tự che và mật khẩu khi hiện đều đọc được trong ô thấp.

- **Sửa căn chỉnh ô mật khẩu:** Padding mặc định đổi từ 12,8,8,8 sang 10,8,10,7, giống ui:TextBox. PART_ContentHost kéo giãn hết chiều ngang và dùng vùng cuộn riêng không có thanh cuộn. Chữ che, mật khẩu khi hiện và chữ gợi ý đều căn giữa theo chiều dọc; Padding vẫn chỉ áp dụng một lần.
