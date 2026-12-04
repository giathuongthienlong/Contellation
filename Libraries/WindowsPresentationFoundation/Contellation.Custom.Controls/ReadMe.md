# Thư viện giao diện Contellation (Core / WPF / MAUI)

Tài liệu tổng cho bộ control giao diện. Mô tả đúng những gì đang có trong nhánh `refactor/customControls`.
Mục nào chưa làm được ghi rõ là **chưa có** hoặc **đề xuất**.

## 1. Kiến trúc

```
Libraries/
├── Core/Contellation.Custom.Core/           netstandard2.0, không phụ thuộc UI
│   ├── Enums/        ApplicationTheme, ControlAppearance, NumberBoxSpinButtonPlacementMode, NumberBoxValidationMode
│   ├── Interfaces/   INumberFormatter, INumberParser
│   ├── Numbers/      NumberValueHelper (giới hạn, làm tròn, bước, định dạng), ValidateNumberFormatter
│   └── Themes/       ThemeKeys (tên khoá chủ đề), ThemePalette (giá trị màu Light/Dark)
├── WindowsPresentationFoundation/
│   ├── Contellation.Custom/                 net6.0-windows, assembly "Contellation.Custom" (tham chiếu Core)
│   └── Contellation.Custom.Controls/        shared project: control WPF + XAML (thư mục này)
└── MAUI/Contellation.Custom.Maui/           net10.0-android(+windows khi build trên Windows, +ios/maccatalyst khi build trên macOS), tham chiếu Core
```

- **Core** chứa phần dùng chung thật sự: enum, logic số của NumberBox, tên khoá và giá trị màu chủ đề.
  - Chọn `netstandard2.0` vì WPF (`net6.0-windows`) và MAUI (`net10.0-*`) đều tham chiếu được, và không phát sinh cảnh báo "net6.0 hết hỗ trợ".
- **WPF** (`Contellation.Custom`) giữ nguyên tên kiểu và namespace cũ.
  - Các kiểu đã chuyển sang Core vẫn giữ namespace cũ, ví dụ `Contellation.Custom.Enums.Control.ControlAppearance` hay `Contellation.Custom.Controls.Boxs.Number.ValidateNumberFormatter`.
  - Assembly WPF có `TypeForwardedTo` (`Contellation.Custom/Properties/TypeForwards.cs`), nên code đang dùng biên dịch lại không cần sửa.
- **MAUI** dùng cùng tên control và tên thuộc tính với WPF khi hợp lý. Namespace riêng: `Contellation.Custom.Maui.Controls`.

## 2. WPF

### 2.1 Tham chiếu

```xml
<ProjectReference Include="..\..\Libraries\WindowsPresentationFoundation\Contellation.Custom\Contellation.Custom.csproj" />
```

`Contellation.Custom` tự kéo theo `Contellation.Custom.Core`.

### 2.2 Merge dictionary nào

Chỉ cần **một** dòng, một trong hai cách sau là đủ:

```xml
<!-- App.xaml -->
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ResourceDictionary Source="pack://application:,,,/Contellation.Custom;component/Generic/Contellation.xaml" />
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

- `Generic/Contellation.xaml` là danh sách duy nhất các dictionary của thư viện:
  - Style.xaml gồm Color, Theme.Light, Converts, Default và FontFamily.
  - Style của từng control: TitleBar, các Box, Button, DataGrid, Calendar/Date/Time, Dragablz, ScrollViewer, Window, **Dialog**, **MessageBox**.
- `Themes/Generic.xaml` là theme mặc định của assembly. `AssemblyInfo.cs` khai báo `ThemeInfo(..., SourceAssembly)`, nên WPF tự tìm file này.
  - File chỉ merge lại `Generic/Contellation.xaml`.
  - Nhờ đó control `ui:*` (đã có `DefaultStyleKey` riêng) vẫn có style kể cả khi ứng dụng không merge gì.
  - Tuy vậy, các khoá dùng chung (màu, converter, ...) chỉ "nhìn thấy" được ở cấp ứng dụng khi đã merge. Vì vậy **khuyến nghị vẫn merge `Generic/Contellation.xaml`**.
- Ứng dụng Contellation hiện merge qua `Systems/Themes/Generic.xaml`, file này merge `Contellation.Custom;component/Generic/Contellation.xaml`. Cách cũ này vẫn hoạt động, không cần sửa.

### 2.3 xmlns

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

Riêng `Dialog` nằm ở `clr-namespace:Contellation.Custom.Controls.Windows.Dialogs;assembly=Contellation.Custom`.

### 2.4 Style ngầm định (implicit) - đã thay đổi

- Thư viện **không còn** tự đổi giao diện control gốc của WPF: `Button`, `RepeatButton`, `TextBox`, `Window`, `DataGrid`, `DataGridColumnHeadersPresenter`, `Calendar`, `DatePickerTextBox`.
- Chỉ các kiểu `ui:*` được tự áp style:
  - mỗi control `ui:*` có `DefaultStyleKeyProperty.OverrideMetadata` trong static constructor;
  - style của nó có `TargetType` là kiểu `ui:*`.
- Muốn control gốc dùng giao diện của thư viện thì gán style có khoá:

| Control gốc | Style có khoá |
|---|---|
| `Button` | `{StaticResource DefaultButtonStyle}` |
| `RepeatButton` | `{StaticResource DefaultRepeatButtonStyle}` |
| `TextBox` | `{StaticResource DefaultTextBoxStyle}` |
| `Window` | `{StaticResource DefaultWindowStyle}` |
| `DataGrid` | `{StaticResource DefaultDataGridStyle}` |
| `Calendar` | `{StaticResource DefaultCalendarStyle}` |

**Lưu ý trùng tên:** `Button`, `TextBox`, `PasswordBox`, `Window`, `DataGrid`, `DatePicker`, `MessageBox` trùng tên kiểu của WPF.

- Trong XAML luôn dùng tiền tố `ui:`.
- Trong C#, khi cùng lúc `using System.Windows.Controls;` và `using Contellation.Custom.Controls;`, hãy viết tên đầy đủ hoặc dùng alias (`using UiButton = Contellation.Custom.Controls.Button;`).
- Đợt này chưa đổi tên để không phá XAML của ứng dụng (xem mục 6).

### 2.5 Đổi chủ đề Light/Dark

```csharp
using Contellation.Custom.Themes;
using Contellation.Custom.Enums.Control;

ThemeManager.Apply(ApplicationTheme.Dark);   // hoặc ThemeManager.Toggle();
```

- `ThemeManager` thêm `Themes/Theme.Dark.xaml` (hoặc `Theme.Light.xaml`) vào **cuối** `Application.Resources.MergedDictionaries`. Nếu đã có dictionary chủ đề thì nó được thay thế.
- Bộ Light mặc định đã có sẵn trong `Generic/Style.xaml`.
- Chỉ những chỗ dùng `DynamicResource` với khoá ở mục 4 mới đổi màu.
- Khoá palette cố định (`Col_xxxxxx`, `C_xxxxxx`) **không** đổi theo chủ đề. DataGrid, Calendar/DatePicker và Dragablz vẫn dùng chủ yếu palette.
- Có `ThemeManager.Apply(ResourceDictionary, theme)` để áp cho riêng một cửa sổ. Ngoài ra có `CurrentTheme` và sự kiện `ThemeChanged`.

### 2.6 Danh sách control WPF

| Control | Lớp cha | Dictionary | Trạng thái |
|---|---|---|---|
| `Window` | `System.Windows.Window` | Windows/Normal/Window.xaml | Đang dùng trong app (MainWindow); màu theo chủ đề |
| `TitleBar` | `Control` | Bars/TitleBars/TitleBar.xaml | Dùng trong template của `Window`; đã sửa OnApplyTemplate/hook |
| `ClientArea` | `Border` | (dùng trong template Window) | Có |
| `Button` | `System.Windows.Controls.Button` | Buttons/Normal/Button.xaml | Đang dùng trong app (LoginUser) |
| `TextBox` | `System.Windows.Controls.TextBox` | Boxs/Text/TextBox.xaml | Có (trong Main.xaml đang bị comment) |
| `PasswordBox` | `ui:TextBox` | Boxs/Password/PasswordBox.xaml | Có; `Password` đã mặc định hai chiều |
| `NumberBox` | `ui:TextBox` | Boxs/Number/NumberBox.xaml | Có; giới hạn Min/Max qua Core |
| `DataGrid` | `System.Windows.Controls.DataGrid` | Datas/DataGrids/DataGrid.xaml | Có, chưa dùng trong app; còn nhiều màu hex |
| `CalendarDatePicker` | `ui:Button` | Datetimes/CalendarDatePickers | Có; `Date` đã mặc định hai chiều |
| `CalendarWithClock`, `ListClock` | `Control` / `ClockBase` | Datetimes/... | Có |
| `DatePicker` | `System.Windows.Controls.DatePicker` | Datetimes/DatePickers | Có |
| `DateTimePicker` | `Control` | Datetimes/DateTimePickers | Có (`SelectedDateTime` hai chiều) |
| `Dialog`, `DialogContainer` | `ContentControl` / `AdornerDecorator` | Windows/Dialogs/Dialog.xaml | Có; nay đã được merge |
| `MessageBox` | `ui:Window` | Windows/MessageBoxs/MessageBox.xaml | Có; nay đã được merge |
| `NotifyIcon` | `FrameworkElement` | (không có XAML) | Có; gỡ khỏi khay khi Unloaded |
| `ResponsiveGrid`, `SimplePanel`, `PassiveScrollViewer` | `Panel` / `ScrollViewer` | (không có XAML riêng) | Có |
| `Element` (attached) | - | - | Placeholder, Icon, CornerRadius, ... |
| Dragablz (`TabablzControl`, `Layout`, ...) | - | Dragablz/*.xaml | Mã bên thứ ba được nhúng vào; giữ nguyên |

## 3. MAUI

### 3.1 Tham chiếu và khởi tạo

```xml
<ProjectReference Include="..\..\Libraries\MAUI\Contellation.Custom.Maui\Contellation.Custom.Maui.csproj" />
```

```csharp
// MauiProgram.cs
using Contellation.Custom.Maui.Hosting;
using Contellation.Custom.Enums.Control;

builder.UseMauiApp<App>()
       .UseContellationControls(ApplicationTheme.Light);
```

- `UseContellationControls` tự thêm bộ màu (`ContellationTheme`) vào `Application.Resources` khi ứng dụng khởi động, nếu App chưa tự merge bộ nào.
- Cũng có thể merge thủ công trong `App.xaml`:

```xml
xmlns:themes="clr-namespace:Contellation.Custom.Maui.Themes;assembly=Contellation.Custom.Maui"
...
<ResourceDictionary.MergedDictionaries>
    <themes:LightTheme />
</ResourceDictionary.MergedDictionaries>
```

- Đổi chủ đề: `Contellation.Custom.Maui.Themes.ThemeManager.Apply(ApplicationTheme.Dark)` hoặc `ThemeManager.Toggle()`.
  - Hàm này cũng đặt `Application.UserAppTheme` tương ứng.

### 3.2 xmlns

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Maui.Controls;assembly=Contellation.Custom.Maui"
```

### 3.3 Danh sách control MAUI

Các control dựng hoàn toàn từ control chuẩn của MAUI (Border, Entry, Button), không có handler riêng cho từng nền tảng.

| Control | Thuộc tính chính (giống WPF) | Khác WPF | Trạng thái |
|---|---|---|---|
| `Button` | `Appearance` (ControlAppearance), `CornerRadius` (int của MAUI, mặc định 4) | Không có MouseOver*/Pressed* brush | Khung đầu tiên |
| `TextBox` | `Text` (hai chiều), `Placeholder`, `ClearButtonEnabled`, `IsReadOnly`, `MaxLength`, `Keyboard`; sự kiện `TextChanged`, `Completed` | Placeholder là thuộc tính thường (WPF dùng `ui:Element.Placeholder`); chưa có Mask/Filter | Khung đầu tiên |
| `PasswordBox` | `Password` (hai chiều), `IsPasswordRevealed`, `RevealButtonEnabled` | Không đổi được `PasswordChar` | Khung đầu tiên |
| `NumberBox` | `Value` (double?, hai chiều), `Minimum`, `Maximum`, `DecimalPlaces`, `SmallChange`, `LargeChange`, `SpinButtonPlacementMode`, `ValidationMode`, `NumberFormatter`; sự kiện `ValueChanged` | Compact và Inline đều hiện nút −/+ ngang; chưa có AcceptsExpression | Khung đầu tiên |

"Khung đầu tiên" nghĩa là:

- đã build được cho `net10.0-android` trên Linux (SDK 10.0.404);
- logic đã được kiểm tra bằng test tạm (net8.0);
- **chưa chạy trên thiết bị hay giả lập**, và chưa build iOS/MacCatalyst/Windows.

## 4. Khoá chủ đề chuẩn hoá

Tên khoá có trong `Contellation.Custom.Core.Themes.ThemeKeys`. Giá trị màu nằm ở `ThemePalette` (Core) và `Themes/Theme.Light.xaml`, `Themes/Theme.Dark.xaml` (WPF). Khi đổi màu phải sửa **cả hai nơi**.

- **WPF:** khoá chính là `SolidColorBrush`. Khoá kiểu `Color` tương ứng có trong `ThemeKeys.Colors`:
  - `...Brush...` đổi thành `...Color...`, ví dụ `ControlBorderBrush` → `ControlBorderColor`;
  - các khoá còn lại thêm hậu tố `Color`, ví dụ `ControlForeground` → `ControlForegroundColor`.
- **MAUI:** khoá chính và khoá `ThemeKeys.Colors` đều là `Color`.
- Luôn dùng `DynamicResource` (WPF) hoặc `SetDynamicResource` / `{DynamicResource}` (MAUI).

| Khoá | Ý nghĩa | Light | Dark |
|---|---|---|---|
| `AccentBrush` | Màu nhấn chính (accent). | `#FFFF6B6B` | `#FFFF6B6B` |
| `AccentBrushLight` | Màu nhấn sáng hơn (hover). | `#FFFF8E8E` | `#FFFF8E8E` |
| `AccentBrushDark` | Màu nhấn đậm hơn (pressed). | `#FFE04A4A` | `#FFE04A4A` |
| `AccentForeground` | Màu chữ trên nền màu nhấn. | `#FFFFFFFF` | `#FFFFFFFF` |
| `ControlForeground` | Màu chữ mặc định của control. | `#FF2B2B2B` | `#FFF3F3F3` |
| `ControlForegroundSecondary` | Màu chữ phụ (mô tả, biểu tượng mờ). | `#FFA6A6A6` | `#FFB3B3B3` |
| `ControlPlaceholderForeground` | Màu chữ gợi ý (placeholder). | `#FFAAAAAA` | `#FF8A8A8A` |
| `ControlBackground` | Nền control. | `#FFFFFFFF` | `#FF2B2B2B` |
| `ControlBackgroundPointerOver` | Nền control khi rê chuột. | `#FFF0F0F0` | `#FF3A3A3A` |
| `ControlBackgroundPressed` | Nền control khi nhấn. | `#FFE0E0E0` | `#FF454545` |
| `ControlBorderBrush` | Viền control. | `#FFCCCCCC` | `#FF4A4A4A` |
| `ControlBorderBrushPointerOver` | Viền control khi rê chuột. | `#FFFF6B6B` | `#FFFF6B6B` |
| `ControlBorderBrushFocused` | Viền control khi có focus. | `#FFFF6B6B` | `#FFFF6B6B` |
| `ControlDisabledBackground` | Nền control khi bị vô hiệu. | `#FFF5F5F5` | `#FF262626` |
| `ControlDisabledForeground` | Chữ control khi bị vô hiệu. | `#FFAAAAAA` | `#FF6E6E6E` |
| `ControlDisabledBorderBrush` | Viền control khi bị vô hiệu. | `#FFD0D0D0` | `#FF3A3A3A` |
| `WindowBackground` | Nền cửa sổ / trang. | `#FFFFFFFF` | `#FF202020` |
| `WindowForeground` | Chữ mặc định của cửa sổ / trang. | `#FF2B2B2B` | `#FFF3F3F3` |
| `WindowBorderBrush` | Viền cửa sổ. | `#FF262E2F` | `#FF3A3A3A` |
| `TitleBarBackground` | Nền thanh tiêu đề. | `#FFA4DFE9` | `#FF2D3236` |
| `TitleBarAreaBackground` | Nền vùng chứa thanh tiêu đề. | `#FFD3E3FD` | `#FF212D3B` |
| `OverlayBrush` | Lớp phủ mờ phía sau hộp thoại. | `#80000000` | `#99000000` |
| `PopupBackground` | Nền popup / menu. | `#FFFFFFFF` | `#FF2B2B2B` |
| `PopupBorderBrush` | Viền popup / menu. | `#33000000` | `#FF4A4A4A` |
| `SeparatorBrush` | Đường kẻ phân cách. | `#FFE0E0E0` | `#FF3A3A3A` |
| `InfoBrush` | Màu thông tin (ControlAppearance.Info). | `#FF03A9F4` | `#FF03A9F4` |
| `SuccessBrush` | Màu thành công (ControlAppearance.Success). | `#FF4CAF50` | `#FF4CAF50` |
| `CautionBrush` | Màu cảnh báo (ControlAppearance.Caution). | `#FFFF9800` | `#FFFF9800` |
| `DangerBrush` | Màu nguy hiểm (ControlAppearance.Danger). | `#FFF44336` | `#FFF44336` |

Kích thước (không đổi theo chủ đề; WPF ở `Generic/Default.xaml`):

| Khoá | WPF | MAUI | Giá trị |
|---|---|---|---|
| `ControlCornerRadius` | CornerRadius | double | 4 |
| `ControlBorderThickness` | Thickness | double | 1 |
| `ControlPadding` | Thickness | Thickness | 11,5,11,6 |
| `ControlFontSize` | double | double | 14 |

Khoá cũ (WPF) vẫn giữ làm alias, có cùng giá trị và đổi theo chủ đề:

| Khoá cũ | Khoá mới |
|---|---|
| `BackgroundBrushShare` | `ControlBackground` |
| `DefaultBorderBrush` | `ControlBorderBrush` |
| `MouseOverBorderBrush` | `ControlBorderBrushPointerOver` |
| `MouseOverBackgroundBrush` | `ControlBackgroundPointerOver` |
| `DisabledBackgroundBrush` / `DisabledForegroundBrush` / `DisabledBorderBrush` | `ControlDisabledBackground` / `ControlDisabledForeground` / `ControlDisabledBorderBrush` |
| `MaskedPromptBrush` | `ControlPlaceholderForeground` |
| `DarkOpacityBrush` | `OverlayBrush` |
| `PrimaryBrush` | `AccentBrush` |
| `SecondaryBorderBrush` | `ControlBorderBrushPointerOver` |
| `MessageBoxForeground` | `ControlForeground` |
| `DefaultCornerRadius` / `DefaultPadding` / `DefaultThickness` / `DefaultFontSize` | `ControlCornerRadius` / `ControlPadding` / `ControlBorderThickness` / `ControlFontSize` (cả hai cùng tồn tại) |

## 5. Thêm control mới (quy ước)

1. Mỗi control một thư mục: `<Nhóm>/<Tên>/<Tên>.cs` + `<Tên>.xaml` (+ `ReadMe.md` nếu cần).
2. Trong static constructor gọi `DefaultStyleKeyProperty.OverrideMetadata(typeof(X), new FrameworkPropertyMetadata(typeof(X)))`. Style có `x:Key="DefaultXStyle"` và một style ngầm định `TargetType="{x:Type ui:X}"` dựa trên nó.
3. Thêm dòng merge vào `Generic/Contellation.xaml`. Khai báo `Page` trong `Contellation.Custom.Controls.projitems`.
4. Màu dùng `DynamicResource` với khoá ở mục 4. Không dùng mã hex trong template.
5. Thuộc tính giá trị mà người dùng hay binding (Value, Text, Password, Date, ...) đặt `BindsTwoWayByDefault`.
6. `[TemplatePart]` phải khớp tên và kiểu trong XAML. `OnApplyTemplate` gỡ handler cũ trước khi gắn lại và chịu được phần template bị thiếu.
7. Logic không phụ thuộc UI (tính toán, định dạng) đặt trong `Contellation.Custom.Core` để MAUI dùng lại.
8. Interface mới dùng tiền tố `In_`. Tham số dùng tiền tố `_` (`_value`). Tài liệu `<summary>` viết bằng tiếng Việt.

## 6. Việc còn lại (đề xuất, chưa làm)

- Đổi tên thư mục sai chính tả: `Boxs` → `Boxes`, `MessageBoxs` → `MessageBoxes`, `Datetimes` → `DateTimes`, `Generic/Converts.xaml` → `Converters.xaml`. Việc này phải sửa mọi pack URI cùng lúc.
- Cân nhắc đổi tên các control trùng tên WPF (ví dụ `UiButton`) hoặc thêm `XmlnsDefinition`.
- Chuyển DataGrid, Calendar/DatePicker và MessageBox sang khoá chủ đề (hiện còn mã hex và palette `Col_*`).
- Bộ màu HighContrast riêng (hiện coi như Dark).
- Giảm cảnh báo nullable trong DataGrid và Dragablz.
- MAUI: thêm control (DatePicker, DataGrid, ...); kiểu Compact cho nút spin; build iOS/MacCatalyst trên macOS và Windows target trên Windows.
- Đưa phép tính breakpoint của `ResponsiveGrid` và logic lọc DataGrid sang Core nếu MAUI cần.

## 7. Build solution trong Visual Studio (Windows)

| Thành phần | Cần cài |
|---|---|
| WPF (`Contellation.Custom`, `Systems`, `Contellation`), Core | .NET SDK có hỗ trợ `net6.0` (SDK 8 hoặc 10 đều được). Trên Windows không cần `EnableWindowsTargeting`. |
| MAUI (`Contellation.Custom.Maui`) | .NET SDK 10 + workload ".NET Multi-platform App UI development" + Android SDK API 36 |

- **Máy không có workload MAUI:** mở `Contellation.WPF.slnf` ở thư mục gốc. Filter này là `Contellation.slnx` bỏ project MAUI.
  - Cách khác: Build > Configuration Manager, bỏ chọn Build của `Contellation.Custom.Maui`.
- **Lỗi build MAUI đã gặp và cách xử lý trong repo:**

| Lỗi | Nguyên nhân | Xử lý |
|---|---|---|
| NETSDK1202 "workload net8.0-android ... out of support" | Project MAUI nhắm `net8.0-*`; .NET MAUI 8 đã hết hỗ trợ từ 05/2025 | Đổi sang `net10.0-*` |
| NU1015 "Microsoft.Maui.Controls ... do not have a version specified" | `Version="$(MauiVersion)"`; `$(MauiVersion)` chỉ có khi workload MAUI được nạp | Thêm bản ghim dự phòng `10.0.110` |
| "SupportedOSPlatformVersion 11.0 cannot be higher than TargetPlatformVersion 1.0" (ios, maccatalyst) | Project khai báo `net8.0-ios` / `net8.0-maccatalyst` trên Windows, nơi không có workload iOS | Chỉ thêm iOS/Mac Catalyst khi build trên macOS |
