# TitleBar — thanh tiêu đề cửa sổ

**TitleBar** (`ui:TitleBar`) là thanh tiêu đề tùy chỉnh: biểu tượng, tiêu đề, nội dung phụ và các nút Thu nhỏ / Phóng to / Khôi phục / Đóng / Trợ giúp.

Được dùng sẵn trong template mặc định của `ui:Window`. Có `DefaultStyleKey` riêng; merge `Generic/Contellation.xaml` như các control khác.

## Khai báo namespace

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

## Tính năng

- Biểu tượng: chuỗi Kind (`fa:House`), enum, `IconGlyph`, `ImageSource`, `UIElement`, hoặc URI ảnh (qua `IconContentConverter`)
- Nút điều hướng dùng `ui:Button` + `TypeAction`, tự có biểu tượng Contellation.Icons
- Ẩn từng nút (`ShowMinimize`, `ShowMaximize`, `ShowClose`, `ShowHelp`)
- Sự kiện `CloseClicked`, `MaximizeClicked`, `MinimizeClicked`, `HelpClicked`
- Nút Đóng tôn trọng `Window.CloseBehavior`: đóng hẳn, thu nhỏ, hoặc ẩn xuống khay (`ui:TrayIcon`) — xem [Đóng hẳn và ẩn xuống khay](#đóng-hẳn-và-ẩn-xuống-khay)
- Template mặc định của `ui:Window` chuyển `Window.Title` và `Window.Icon` xuống TitleBar

## Dùng trong `ui:Window` (mới)

`ui:Window` có ba thuộc tính cho thanh tiêu đề:

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `TitleBar` | `object?` | `null` | TitleBar do người dùng cung cấp (thường là `ui:TitleBar`, nhưng có thể là bất kỳ phần tử nào). `null` → dùng TitleBar mặc định của thư viện. |
| `ShowTitleBar` | `bool` | `true` | `False` để ẩn hẳn vùng tiêu đề. |
| `ActualTitleBar` | `object?` (chỉ đọc) | - | Thanh đang hiển thị = `TitleBar ?? DefaultTitleBar`. Template dùng thuộc tính này. |
| `DefaultTitleBar` | `ui:TitleBar` (chỉ đọc, CLR) | tạo khi cần | TitleBar mặc định; có thể chỉnh từ code (`ShowHelp`, sự kiện...). |

- `Title` và `Icon` của cửa sổ được gắn xuống TitleBar mặc định; với `ui:TitleBar` tự đặt, chúng cũng được gắn **nếu** bạn chưa gán `Title`/`Icon` cho nó.
- Template `ui:Window` trình bày thanh qua `PART_TitleBarHost` (ContentPresenter) trong `PART_TitleBarArea`.

```xml
<!-- Mặc định: không khai báo gì, thư viện tự tạo TitleBar -->
<ui:Window Title="Contellation" Icon="pack://application:,,,/Assets/app.png">
    ...
</ui:Window>

<!-- Tự cung cấp TitleBar -->
<ui:Window Title="Contellation">
    <ui:Window.TitleBar>
        <ui:TitleBar Icon="fa:House" ShowHelp="True" HelpClicked="TitleBar_HelpClicked">
            <ui:TitleBar.Header>
                <TextBox Width="220" ui:Element.Placeholder="Tìm kiếm..." />
            </ui:TitleBar.Header>
        </ui:TitleBar>
    </ui:Window.TitleBar>
    ...
</ui:Window>

<!-- Ẩn thanh tiêu đề -->
<ui:Window ShowTitleBar="False" />
```

```csharp
// Chỉnh TitleBar mặc định từ code
myWindow.DefaultTitleBar.ShowHelp = true;
myWindow.DefaultTitleBar.HelpClicked += (s, e) => ShowHelp();
```

## Đóng hẳn và ẩn xuống khay

`ui:Window` có `CloseBehavior` quyết định nút **Đóng** (nút X của TitleBar, Alt+F4, `Close()`) làm gì:

| `CloseBehavior` | Bấm Đóng |
|---|---|
| `Close` (mặc định) | Đóng hẳn cửa sổ như WPF thường. `ShutdownOnClose="True"` → tắt luôn ứng dụng khi cửa sổ đóng. |
| `HideToTray` | Huỷ đóng, ẩn cửa sổ xuống khay hệ thống (`ui:TrayIcon`). Nhấn đúp icon hoặc menu **Mở** để hiện lại; menu **Thoát** để tắt hẳn. |
| `Minimize` | Huỷ đóng, chỉ thu nhỏ xuống thanh tác vụ. |

Thuộc tính / phương thức khác:

| Tên | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `TrayIcon` | `ui:TrayIcon?` | `null` | Icon khay tự đặt. `null` → `DefaultTrayIcon` (icon = `Window.Icon`, tooltip = `Title`, menu Mở/Thoát). |
| `MinimizeToTray` | `bool` | `false` | Bấm Thu nhỏ cũng ẩn xuống khay. |
| `AlwaysShowTrayIcon` | `bool` | `false` | Luôn hiện icon trong khay (mặc định chỉ hiện khi cửa sổ đang ẩn trong khay). |
| `ShutdownOnClose` | `bool` | `false` | Khi cửa sổ đóng hẳn thì gọi `Application.Shutdown()`. |
| `IsInTray` | `bool` (chỉ đọc) | - | Cửa sổ đang ẩn trong khay. |
| `IsClosingForReal` | `bool` (CLR) | - | Đọc trong handler `Closing`: `true` = đóng thật, `false` = sắp ẩn/thu nhỏ. |
| `HideToTray()` / `RestoreFromTray()` | phương thức | - | Ẩn xuống khay / hiện lại (bỏ thu nhỏ, kích hoạt). |
| `ExitApplication()` | phương thức | - | Thoát thật ứng dụng (bỏ qua `CloseBehavior`). |
| `ForceClose()` | phương thức | - | Đóng thật riêng cửa sổ này (bỏ qua `CloseBehavior`). |
| `HiddenToTray` | sự kiện | - | Sau khi cửa sổ đã ẩn xuống khay (ví dụ để hiện balloon). |

- `Closing` vẫn huỷ được như thường: handler đặt `e.Cancel = true` thì cửa sổ không đóng **và** cũng không ẩn.
- Tắt ứng dụng (`Application.Shutdown()`, `TitleBar.ForceShutdown`, menu Thoát) luôn đóng thật, không bị giữ lại trong khay.
- Icon khay được gỡ và giải phóng khi cửa sổ đóng hẳn / ứng dụng tắt.

```xml
<!-- Bấm X: ẩn xuống khay. Thoát hẳn qua menu khay. -->
<ui:Window Title="Contellation" Icon="pack://application:,,,/Assets/app.png"
           CloseBehavior="HideToTray" MinimizeToTray="True" />

<!-- Đóng hẳn và tắt ứng dụng -->
<ui:Window Title="Contellation" CloseBehavior="Close" ShutdownOnClose="True" />

<!-- Icon khay tự cấu hình -->
<ui:Window Title="Contellation" CloseBehavior="HideToTray" AlwaysShowTrayIcon="True">
    <ui:Window.TrayIcon>
        <ui:TrayIcon ToolTipText="Contellation đang chạy" OpenMenuText="Mở" ExitMenuText="Thoát" />
    </ui:Window.TrayIcon>
</ui:Window>
```

```csharp
// Hiện balloon lần đầu ẩn xuống khay
HiddenToTray += (s, e) => ActualTrayIcon.ShowBalloon("Contellation", "Ứng dụng vẫn chạy trong khay.");

// Phân biệt đóng thật / ẩn trong Closing
Closing += (s, e) =>
{
    if (IsClosingForReal && HasUnsavedChanges) { e.Cancel = !ConfirmDiscard(); }
};
```

Chi tiết icon khay: [TrayIcon/ReadMe.md](../../TrayIcon/ReadMe.md).

## Bảng thuộc tính

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `Title` | `string?` | `null` | Chữ tiêu đề bên trái (cạnh biểu tượng). |
| `Icon` | `object?` | `null` | Biểu tượng góc trái. `null` thì ẩn. |
| `Header` | `object?` | `null` (hàm tạo gán TextBlock theo `Title`) | Nội dung bổ sung bên phải vùng tiêu đề, trước nhóm nút. Gán trong XAML sẽ thay nội dung mặc định. |
| `CenterContent` | `object?` | `null` | Dành cho template tùy chỉnh; template mặc định chưa trình bày. |
| `TrailingContent` | `object?` | `null` | Dành cho template tùy chỉnh; template mặc định chưa trình bày. |
| `IsMaximized` | `bool` | `false` | Cửa sổ đang phóng to (chỉ gán từ trong thư viện). |
| `ShowMinimize` | `bool` | `true` | Hiện nút Thu nhỏ. |
| `ShowMaximize` | `bool` | `true` | Hiện nút Phóng to / Khôi phục. |
| `ShowClose` | `bool` | `true` | Hiện nút Đóng. |
| `ShowHelp` | `bool` | `false` | Hiện nút Trợ giúp. Nhấn chỉ phát `HelpClicked`. |
| `CanMaximize` | `bool` | `true` | Cho phép đổi trạng thái phóng to. |
| `ForceShutdown` | `bool` | `false` | `true`: nút Đóng gọi `Application.Shutdown()` thay vì đóng cửa sổ (đóng thật, bỏ qua `Window.CloseBehavior`). |
| `CloseWindowByDoubleClickOnIcon` | `bool` | `false` | Nhấn đúp biểu tượng để đóng cửa sổ. |
| `TemplateButtonCommand` | `IRelayCommand` | gán trong hàm tạo | Lệnh nút trong template, tham số `ButtonAction`. Không gán từ XAML. |
| `MaximizeActionOverride` | `Action<TitleBar, Window>?` | `null` | Thay hành vi phóng to / khôi phục. |
| `MinimizeActionOverride` | `Action<TitleBar, Window>?` | `null` | Thay hành vi thu nhỏ. |

## Sự kiện

| Sự kiện | Khi nào | Ghi chú |
|---|---|---|
| `CloseClicked` | Nhấn Đóng | Phát *trước* khi đóng cửa sổ / tắt ứng dụng. |
| `MaximizeClicked` | Nhấn Phóng to hoặc Khôi phục | Phát *trước* khi đổi `WindowState`. |
| `MinimizeClicked` | Nhấn Thu nhỏ | Phát *trước* khi thu nhỏ. |
| `HelpClicked` | Nhấn Trợ giúp | Không có hành vi sẵn; ứng dụng tự xử lý. |
| `WndProcInvoked` | Mỗi thông điệp hook HWND | Cho phép can thiệp thêm. |

## Ví dụ

```xml
<!-- Đi cùng ui:Window: Title và Icon cửa sổ được chuyển xuống TitleBar -->
<ui:Window Title="Contellation"
           Icon="pack://application:,,,/Assets/app.png">
    ...
</ui:Window>
```

```xml
<!-- Tự đặt TitleBar: biểu tượng Kind, hiện nút Trợ giúp -->
<ui:TitleBar Title="Hồ sơ nhân sự"
             Icon="fa:House"
             ShowHelp="True"
             HelpClicked="TitleBar_HelpClicked" />
```

```xml
<!-- Chỉ hiện nút Đóng -->
<ui:TitleBar Title="Hộp thoại"
             ShowMinimize="False"
             ShowMaximize="False"
             ShowClose="True" />
```

Nút Help / Minimize / Maximize / Restore / Close dùng Kind `fa:CircleQuestion`, `fa:WindowMinimize`, `fa:WindowMaximize`, `fa:WindowRestore`, `fa:Xmark`. Chi tiết: [Button](../../Buttons/Normal/ReadMe.md).

## Chủ đề (Light / Dark / HighContrast)

Chữ tiêu đề dùng `C_TextPrimaryBrush`. Nền thanh trong template `ui:Window` dùng `C_TitleBarBackgroundBrush` / `C_TitleBarAreaBackgroundBrush`. Màu chữ nút khi rê chuột dùng `C_TextSecondaryBrush` (không còn màu `Gray` cố định). Nút Đóng khi rê chuột dùng `C_ErrorBrush`.

```csharp
ThemeManager.Apply(ApplicationTheme.Dark); // hoặc HighContrast
```

## Style

- `TitleBar`: khoá `DefaultTitleBarStyle` (mới; style ngầm định giữ nguyên). Tuỳ biến bằng `<Style BasedOn="{StaticResource DefaultTitleBarStyle}" TargetType="{x:Type ui:TitleBar}">`.
- `ui:Window`: khoá `DefaultUiWindowStyle` (mới, gốc là `DefaultCustomWindowStyle`).

## Chuyển từ cách cũ

- `TitleBar.Icon` trước là `string` (hiện nguyên chữ). Nay là `object`: Kind, ảnh cửa sổ, hoặc phần tử giao diện.
- `ui:Window` đã gắn `Icon="{TemplateBinding Icon}"`, nên icon cửa sổ hiện trên thanh tiêu đề.
- Nút điều hướng không còn chữ `"O"` / `"X"`.

Xem [Element](../../Attachs/ReadMe.md) và [`Libraries/Icons/ReadMe.md`](../../../../Icons/ReadMe.md).
