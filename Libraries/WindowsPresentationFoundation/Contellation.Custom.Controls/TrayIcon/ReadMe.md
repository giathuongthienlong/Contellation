# TrayIcon — icon khay hệ thống (`ui:TrayIcon`)

`ui:TrayIcon` là icon khay hệ thống (system tray) **tự viết trong thư viện**: gọi thẳng `Shell_NotifyIconW` (Unicode, hiện đúng tiếng Việt),
nhận thông điệp qua một `HwndSource` ẩn — không dùng WinForms `NotifyIcon`, không thư viện ngoài.
Dùng riêng được, nhưng tiện nhất là gắn với `ui:Window` để có **ẩn xuống khay** khi bấm Đóng (xem [TitleBar / Window](../Bars/TitleBars/ReadMe.md#đóng-hẳn-và-ẩn-xuống-khay)).

## Khai báo namespace

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

## Tính năng

- `Icon` (`ImageSource`; để trống → icon cửa sổ, rồi icon của file .exe), `ToolTipText`.
- `Visibility`: `Visible` = đang hiện trong khay, `Collapsed`/`Hidden` = gỡ khỏi khay. `Show()` / `Hide()`.
- Menu chuột phải: mặc định **Mở / Thoát** (`OpenMenuText`, `ExitMenuText` để đổi chữ). Gán `ContextMenu` để thay menu riêng; `ShowDefaultMenu="False"` để tắt menu.
- Nhấn đúp → mở lại cửa sổ (`OpenOnDoubleClick`, mặc định bật); `OpenOnLeftClick` để mở bằng một cú nhấn.
- Thông báo balloon: `ShowBalloon(title, message, TrayBalloonIcon.Info, silent)`.
- Lệnh: `TrayIcon.OpenCommand`, `TrayIcon.ExitCommand` (dùng trong menu riêng), `LeftClickCommand`, `DoubleClickCommand`, `CommandParameter`.
- Tự đăng ký lại khi Explorer khởi động lại (thông điệp `TaskbarCreated`); tự gỡ icon và giải phóng HICON khi ứng dụng tắt (`Dispose`).

## Thuộc tính

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `Icon` | `ImageSource?` | `null` | Icon trong khay. Gắn với `ui:Window` mà không đặt → lấy `Window.Icon`. |
| `ToolTipText` | `string?` | `null` | Chữ khi rê chuột. Gắn với `ui:Window` mà không đặt → lấy `Window.Title`. |
| `Visibility` | `Visibility` | `Visible` | Hiện/ẩn trong khay. Với `ui:Window`, cửa sổ tự điều khiển (xem `AlwaysShowTrayIcon`). |
| `ContextMenu` | `ContextMenu?` | `null` | Menu riêng; `null` → `DefaultMenu` (Mở/Thoát). |
| `ShowDefaultMenu` | `bool` | `true` | Hiện menu Mở/Thoát khi chưa có `ContextMenu`. |
| `OpenMenuText` / `ExitMenuText` | `string` | `"Open"` / `"Exit"` | Chữ của menu mặc định. |
| `OpenOnDoubleClick` | `bool` | `true` | Nhấn đúp mở lại cửa sổ. |
| `OpenOnLeftClick` | `bool` | `false` | Nhấn trái một lần mở lại cửa sổ. |
| `LeftClickCommand` / `DoubleClickCommand` | `ICommand?` | `null` | Lệnh khi nhấn trái / nhấn đúp (tham số `CommandParameter`). |
| `IsInTray` | `bool` (chỉ đọc) | - | Icon đang thực sự có trong khay. |
| `OwnerWindow` | `Window?` (CLR) | `null` | Cửa sổ được mở lại / thoát. `ui:Window` tự gán. |
| `DefaultMenu` | `ContextMenu` (CLR, chỉ đọc) | tạo khi cần | Menu Mở/Thoát mặc định — có thể thêm mục từ code. |

## Sự kiện

| Sự kiện | Ghi chú |
|---|---|
| `TrayLeftClick`, `TrayMiddleClick`, `TrayDoubleClick` | Chuột trên icon. |
| `TrayRightClick` | Trước khi mở menu; `Handled = true` để không mở menu. |
| `BalloonClicked`, `BalloonClosed` | Người dùng nhấn / đóng (hoặc hết giờ) balloon. |
| `OpenRequested` | Trước khi mở lại cửa sổ (menu Mở, nhấn đúp). `Handled = true` để tự xử lý. |
| `ExitRequested` | Trước khi thoát (menu Thoát). `Handled = true` để tự xử lý (ví dụ hỏi xác nhận). |

## Ví dụ

```xml
<!-- Gắn với ui:Window: bấm X thì ẩn xuống khay; menu Mở/Thoát có sẵn -->
<ui:Window Title="Contellation" Icon="pack://application:,,,/Assets/app.png"
           CloseBehavior="HideToTray">
    <ui:Window.TrayIcon>
        <ui:TrayIcon OpenMenuText="Mở Contellation" ExitMenuText="Thoát" />
    </ui:Window.TrayIcon>
    ...
</ui:Window>
```

```xml
<!-- Menu riêng: dùng lệnh có sẵn của TrayIcon cho Mở/Thoát -->
<ui:TrayIcon ToolTipText="Contellation" ExitRequested="Tray_ExitRequested">
    <ui:TrayIcon.ContextMenu>
        <ContextMenu>
            <MenuItem Header="Mở" Command="{x:Static ui:TrayIcon.OpenCommand}" />
            <MenuItem Header="Cài đặt" Click="Settings_Click" />
            <Separator />
            <MenuItem Header="Thoát" Command="{x:Static ui:TrayIcon.ExitCommand}" />
        </ContextMenu>
    </ui:TrayIcon.ContextMenu>
</ui:TrayIcon>
```

```csharp
// Thông báo balloon
myWindow.ActualTrayIcon.ShowBalloon("Contellation", "Ứng dụng vẫn chạy trong khay.", TrayBalloonIcon.Info);

// Hỏi trước khi thoát từ menu khay
private void Tray_ExitRequested(object sender, RoutedEventArgs e)
{
    if (MessageBox.Show("Thoát ứng dụng?", "Contellation", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
    {
        e.Handled = true; // giữ ứng dụng
    }
}
```

## Ghi chú

- Dùng riêng (không qua `ui:Window`): đặt `ui:TrayIcon` trong cây giao diện hoặc tạo từ code, gán `OwnerWindow` nếu muốn menu Mở/Thoát điều khiển cửa sổ đó. Không có `OwnerWindow` thì Mở dùng `Application.MainWindow`, Thoát gọi `Application.Shutdown()`.
- Icon được vẽ lại theo cỡ icon nhỏ của hệ thống (`SM_CXSMICON`) nên ảnh PNG/ICO/vector đều dùng được.

## `NotifyIcon` (cũ)

`NotifyIcon` / `NotifyIconService` vẫn được giữ để tương thích (namespace nội bộ đổi thành `Contellation.Custom.Controls.Trays.Internal`).
Nó có `Icon`, `TooltipText`, `Menu`, `FocusOnLeftClick`, `MenuOnRightClick` và các sự kiện `LeftClick`, `LeftDoubleClick`, `RightClick`, ...
Mã mới nên dùng `ui:TrayIcon`.

```xml
<ui:NotifyIcon TooltipText="Contellation" />
```
