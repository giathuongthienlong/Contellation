# Thư viện giao diện Contellation (Core / WPF / MAUI)

Tài liệu tổng cho bộ control giao diện. Mô tả đúng những gì đang có trong nhánh `refactor/controls`. Quy ước viết code: [`../CODING_CONVENTIONS.md`](../CODING_CONVENTIONS.md).
Mục nào chưa làm được ghi rõ là **chưa có** hoặc **đề xuất**.

## 1. Kiến trúc

```
Libraries/
├── Core/Contellation.Custom.Core/           netstandard2.0, không phụ thuộc UI
│   ├── Enums/        ApplicationTheme, ControlAppearance, NumberBoxSpinButtonPlacementMode, NumberBoxValidationMode
│   ├── Interfaces/   INumberFormatter, INumberParser
│   ├── Numbers/      NumberValueHelper (giới hạn, làm tròn, bước, định dạng), ValidateNumberFormatter
│   └── Themes/       ThemeKeys (tên khoá chủ đề), ThemePalette (giá trị màu Light/Dark/HighContrast)
├── WindowsPresentationFoundation/
│   ├── Contellation.Custom/                 net6.0-windows, assembly "Contellation.Custom" (tham chiếu Core)
│   └── Contellation.Custom.Controls/        shared project: control WPF + XAML (thư mục này)
└── MAUI/Contellation.Custom.Maui/           net10.0-android(+windows khi build trên Windows, +ios/maccatalyst khi build trên macOS), tham chiếu Core
```

- **Core** chứa phần dùng chung thật sự: enum, logic số của NumberBox, tên khoá và giá trị màu chủ đề.
  - Chọn `netstandard2.0` vì WPF (`net6.0-windows`) và MAUI (`net10.0-*`) đều tham chiếu được, và không phát sinh cảnh báo "net6.0 hết hỗ trợ".
- **WPF** (`Contellation.Custom`) giữ nguyên tên kiểu và namespace cũ.
  - Các kiểu đã chuyển sang Core vẫn giữ namespace cũ, ví dụ `Contellation.Custom.Enums.Control.ControlAppearance` hay `Contellation.Custom.Controls.Boxs.Number.ValidateNumberFormatter`.
  - **Namespace giữ nguyên dù thư mục đã đổi tên** (`Boxs` → `Boxes`, `Datetimes` → `DateTimes`, `MessageBoxs` → `MessageBoxes`): chỉ đường dẫn file/pack URI đổi, namespace C# và `xmlns` trong ứng dụng vẫn như cũ.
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
  - Style.xaml gồm Color, Theme.Light, Converters, Default và FontFamily.
  - Style của từng control: TitleBar, các Box, Button, DataGrid, Calendar/Date/Time, TabControl, Loading, ScrollViewer, Window, **Dialog**, **MessageBox**.
- `Themes/Generic.xaml` là theme mặc định của assembly. `AssemblyInfo.cs` khai báo `ThemeInfo(..., SourceAssembly)`, nên WPF tự tìm file này.
  - File chỉ merge lại `Generic/Contellation.xaml`.
  - Nhờ đó control `ui:*` (đã có `DefaultStyleKey` riêng) vẫn có style kể cả khi ứng dụng không merge gì.
  - Tuy vậy, các khoá dùng chung (màu, converter, ...) chỉ "nhìn thấy" được ở cấp ứng dụng khi đã merge. Vì vậy **khuyến nghị vẫn merge `Generic/Contellation.xaml`**.
- Ứng dụng Contellation hiện merge qua `Systems/Themes/Generic.xaml`, file này merge `Contellation.Custom;component/Generic/Contellation.xaml`. Cách cũ này vẫn hoạt động, không cần sửa.

### 2.3 xmlns

```xml
xmlns:ui="http://schemas.contellation.com/wpf"                                    <!-- mới (XmlnsDefinition), ngắn hơn -->
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom" <!-- cũ, vẫn dùng được -->
xmlns:icons="http://schemas.contellation.com/icons"
```

- URI `http://schemas.contellation.com/wpf` chỉ ánh xạ namespace `Contellation.Custom.Controls`.
- Interactivity và các namespace con, ví dụ `Controls.Bars.Snack` của `SnackbarPresenter`, vẫn dùng `clr-namespace`.

`Dialog` nay cũng nằm trong `Contellation.Custom.Controls` (trước ở `Contellation.Custom.Controls.Windows.Dialogs`): dùng chung `xmlns:ui`.

### 2.4 Style ngầm định (implicit) - đã thay đổi

- Thư viện **không còn** tự đổi giao diện control gốc của WPF: `Button`, `RepeatButton`, `TextBox`, `Window`, `DataGrid`, `DataGridColumnHeadersPresenter`, `Calendar`, `DatePickerTextBox`, và (từ đợt `refactor/controls`) `ComboBox`, `ComboBoxItem`, `CheckBox`, `RadioButton`, `ScrollBar`, `ScrollViewer`.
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
| `ComboBox` / `ComboBoxItem` | `{StaticResource DefaultComboBoxStyle}` / `DefaultComboBoxItemStyle` (hoặc dùng `ui:ComboBox`) |
| `CheckBox` | `{StaticResource DefaultCheckBoxStyle}` (hoặc `ui:CheckBox`) |
| `RadioButton` | `{StaticResource DefaultRadioButtonStyle}` (hoặc `ui:RadioButton`) |
| `ScrollBar` | `{StaticResource UiScrollBar}` |
| `ScrollViewer` | `{StaticResource UiScrollViewer}` (hoặc `ui:PassiveScrollViewer`) |
| `TabControl` / `TabItem` | `DefaultTabControlStyle` / `DefaultTabItemStyle` (hoặc `ui:TabControl` kéo-thả) |
| `StatusBar`, `RichTextBox`, `ToggleButton` | `DefaultStatusBarStyle`, `DefaultRichTextBoxStyle`, `DefaultToggleButtonStyle` |
| `ListBox` / `ListBoxItem` | `DefaultListBoxStyle` / `DefaultListBoxItemStyle` |
| `TreeView` / `TreeViewItem` | `DefaultTreeViewStyle` / `DefaultTreeViewItemStyle` |
| `Frame`, `Page`, `Separator`, `Slider` | `DefaultFrameStyle`, `DefaultPageStyle`, `DefaultSeparatorStyle`, `DefaultSliderStyle` |
| `TextBlock`, `AccessText`, `Label`, `ToolTip` | `DefaultTextBlockStyle`, `DefaultAccessTextStyle`, `DefaultLabelStyle`, `DefaultToolTipStyle` |

Các dòng `TabControl` → `ToolTip` ở trên là mới (đợt rà soát control): trước đây các dictionary này khai báo style ngầm định cho control gốc
(một số chưa được merge nên không có hiệu lực); nay là style có khoá, và các dictionary đã được merge trong `Generic/Contellation.xaml`.

**Quy tắc `OverridesDefaultStyle` (tránh lỗi khởi tạo control):**

- Style mặc định (theme style) của control `ui:*` - tức style ngầm định theo `TargetType` và mọi style nằm trong chuỗi `BasedOn` của nó - **không được** có `<Setter Property="OverridesDefaultStyle" .../>`. Nếu có, WPF ném `InvalidOperationException: Cannot set OverridesDefaultStyle property in the default Style` và bọc thành `XamlParseException: Initialization of '...Button' threw an exception`.
- Style có khoá và chỉ dùng qua `Style="{StaticResource ...}"` (ví dụ `ClearButtonStyle`, `RevealPasswordButtonStyle`, `DefaultTextBoxStyle`, `DefaultWindowStyle`, `DefaultDataGridStyle`) thì được đặt `OverridesDefaultStyle`. Nếu một style có khoá cho `ui:*` không đặt nó, WPF vẫn nạp thêm theme style của control đó.
- Vì vậy phần thân dùng chung của `DefaultTextBoxStyle`, `DefaultWindowStyle`, `DefaultDataGridStyle` nằm ở `Default...BaseStyle` (không có `OverridesDefaultStyle`); `ui:PasswordBox`, `ui:Window`, `ui:DataGrid` kế thừa từ đó, còn style có khoá cho control gốc kế thừa `BaseStyle` và thêm `OverridesDefaultStyle`.

**Lưu ý trùng tên:** `Button`, `TextBox`, `PasswordBox`, `Window`, `DataGrid`, `DatePicker`, `MessageBox` trùng tên kiểu của WPF.

- Trong XAML luôn dùng tiền tố `ui:`.
- Trong C#, khi cùng lúc `using System.Windows.Controls;` và `using Contellation.Custom.Controls;`, hãy viết tên đầy đủ hoặc dùng alias (`using UiButton = Contellation.Custom.Controls.Button;`).
- Đợt này chưa đổi tên để không phá XAML của ứng dụng (xem mục 6).

### 2.5 Đổi chủ đề Light/Dark/HighContrast

```csharp
using Contellation.Custom.Themes;
using Contellation.Custom.Enums.Control;

ThemeManager.Apply(ApplicationTheme.Dark);   // hoặc ApplicationTheme.HighContrast, hoặc ThemeManager.Toggle() (Light ↔ Dark)
```

- `ThemeManager` thêm `Themes/Theme.Dark.xaml` (hoặc `Theme.Light.xaml`, `Theme.HighContrast.xaml`) vào **cuối** `Application.Resources.MergedDictionaries`. Nếu đã có dictionary chủ đề thì nó được thay thế.
- Bộ Light mặc định đã có sẵn trong `Generic/Style.xaml`.
- Chỉ những chỗ dùng `DynamicResource` với khoá ở mục 4 mới đổi màu.
- Khoá palette cố định (`Col_xxxxxx`, `C_xxxxxx`) **không** đổi theo chủ đề.
  - DataGrid, Calendar, DatePicker, DateTimePicker, ListClock, CalendarWithClock, MessageBox, TextBox, NumberBox và nút theo `Appearance` (Info/Success/Caution/Danger) **đã chuyển sang khoá chủ đề** (mục 4), nên đổi màu theo Light/Dark/HighContrast.
  - Còn dùng màu cố định: vài màu viền của `Button` theo `Appearance` (`Col_FFFFFF`...). Nút tiêu đề khi rê chuột đã dùng `ControlForegroundSecondary`.
  - Giá trị màu "Light" của các control trên giữ như cũ, trừ: nền hover của ngày trong Calendar (trước là trắng 8% nên gần như vô hình, nay là đen 8%), và chữ/nút xoá của DatePicker (trước là trắng, nay theo `ControlForeground`).
- Có `ThemeManager.Apply(ResourceDictionary, theme)` để áp cho riêng một cửa sổ. Ngoài ra có `CurrentTheme` và sự kiện `ThemeChanged`.

### 2.6 Danh sách control WPF

| Control | Lớp cha | Dictionary | Trạng thái |
|---|---|---|---|
| `Window` | `System.Windows.Window` | Windows/Normal/Window.xaml | Đang dùng trong app (MainWindow); màu theo chủ đề; `TitleBar` tuỳ chỉnh / `ShowTitleBar`; **đóng hẳn / ẩn xuống khay** (`CloseBehavior`, `TrayIcon`) ([hướng dẫn](Bars/TitleBars/ReadMe.md)) |
| `TitleBar` | `Control` | Bars/TitleBars/TitleBar.xaml | Dùng trong template của `Window`; [hướng dẫn](Bars/TitleBars/ReadMe.md) |
| `ClientArea` | `Border` | (dùng trong template Window) | Có |
| `Button` | `System.Windows.Controls.Button` | Buttons/Normal/Button.xaml | Đang dùng trong app (LoginUser); [hướng dẫn](Buttons/Normal/ReadMe.md) |
| `TextBox` | `System.Windows.Controls.TextBox` | Boxes/Text/TextBox.xaml | Có; [hướng dẫn](Boxes/Text/Readme.md) |
| `PasswordBox` | `ui:TextBox` | Boxes/Password/PasswordBox.xaml | Có; `Password` hai chiều; [hướng dẫn](Boxes/Password/Readme.md) |
| `NumberBox` | `ui:TextBox` | Boxes/Number/NumberBox.xaml | Có; giới hạn Min/Max qua Core; [hướng dẫn](Boxes/Number/Readme.md) |
| `DataGrid` | `System.Windows.Controls.DataGrid` | Datas/DataGrids/DataGrid.xaml | Có, chưa dùng trong app; lọc cột, **phân trang, LoadMore, nhóm**; [hướng dẫn](Datas/DataGrids/ReadMe.md) |
| `ComboBox`, `CheckComboBox`, `GridComboBox` | `ComboBox` / `ui:ComboBox` | Boxes/Combo/ComboBox.xaml | Mới: tìm kiếm, LoadMore, chọn nhiều, dạng bảng; [hướng dẫn](Boxes/Combo/ReadMe.md) |
| `CheckBox` | `System.Windows.Controls.CheckBox` | Boxes/Check/CheckBox.xaml | Biểu tượng tuỳ chỉnh theo trạng thái; [hướng dẫn](Boxes/Check/ReadMe.md) |
| `RadioButton`, `ClockRadioButton` | `RadioButton` / `ui:RadioButton` | Buttons/Radio/RadioButton.xaml | [hướng dẫn](Buttons/Radio/ReadMe.md) |
| `DropDownButton` | `ui:Button` | Buttons/DropDown/DropDownButton.xaml | Nút có menu; [hướng dẫn](Buttons/DropDown/ReadMe.md) |
| `Flyout` | `ContentControl` | Flyouts/Flyout.xaml | [hướng dẫn](Flyouts/ReadMe.md) |
| `ToggleSwitch` | `ToggleButton` | Toggles/ToggleSwitchs/ToggleSwitch.xaml | [hướng dẫn](Toggles/ToggleSwitchs/ReadMe.md) |
| `DynamicScrollViewer`, `DynamicScrollBar` | `PassiveScrollViewer` / `ScrollBar` | Scrolls/... | [hướng dẫn](Scrolls/ReadMe.md) |
| `CalendarDatePicker` | `ui:Button` | DateTimes/CalendarDatePickers | Có; `Date` đã mặc định hai chiều |
| `CalendarWithClock`, `ListClock` | `Control` / `ClockBase` | DateTimes/... | Có |
| `DatePicker` | `System.Windows.Controls.DatePicker` | DateTimes/DatePickers | Có |
| `DateTimePicker` | `Control` | DateTimes/DateTimePickers | Có (`SelectedDateTime` hai chiều) |
| `Dialog`, `DialogContainer` | `ContentControl` / `AdornerDecorator` | Windows/Dialogs/Dialog.xaml | Có; nay đã được merge |
| `MessageBox` | `ui:Window` | Windows/MessageBoxes/MessageBox.xaml | Có; nay đã được merge |
| `TrayIcon` | `FrameworkElement` | (không có XAML) | Mới: icon khay hệ thống tự viết (Shell_NotifyIconW), menu Mở/Thoát mặc định, balloon; gắn với `ui:Window` ([hướng dẫn](TrayIcon/ReadMe.md)) |
| `NotifyIcon` | `FrameworkElement` | (không có XAML) | Cũ, giữ để tương thích; nên dùng `TrayIcon` |
| `Loading`, `LoadingScreen` | `Control` / `ContentControl` | Loadings/Normal/Loading.xaml, Loadings/Screen/LoadingScreen.xaml | 9 kiểu chỉ báo, `Size`, style mặc định có khoá + style riêng; **tiến độ %** theo số lượng/dung lượng (`IsIndeterminate=False`, `Value`/`Maximum`, `ProgressUnit`); lớp phủ chờ tải ([hướng dẫn](Loadings/ReadMe.md)) |
| `ResponsiveGrid`, `SimplePanel`, `PassiveScrollViewer` | `Panel` / `ScrollViewer` | (không có XAML riêng) | Có |
| `Element` (attached) | - | - | Placeholder, Icon (Kind), CornerRadius, ... — [hướng dẫn](Attachs/ReadMe.md) |
| `TabControl`, `TabItem` (+ `TabView`, `TabViewItem`) | `TabControl` / `TabItem` | Tabs/TabControls/TabControl.xaml | Mới: kéo-thả đổi thứ tự, chuyển giữa control, tách cửa sổ; [hướng dẫn](Tabs/ReadMe.md) |
| `Scheduletimeline`, `TimeBar` | `Control` | DateTimes/Scheduletimelines, DateTimes/TimeBars | Viết lại: tự vẽ (OnRender) + ảo hoá cho mượt; TimeBar tích hợp vào thước thời gian; `JobClick`, `ZoomTo`/`GoToNow`; `TimeBar` vẫn dùng riêng được; [hướng dẫn](DateTimes/Scheduletimelines/ReadMe.md) |
| `Gravatar` | `ContentControl` | Gravatars/Gravatar.xaml | `Email` (ảnh gravatar.com tải nền + đệm), `Size`, `Shape` (Square/Rounded/Circle), `Fallback` (Identicon/Initials/None); [hướng dẫn](Gravatars/ReadMe.md) |
| `Toast`, `ToastWindow`, `ToastService` | `Control` / `Window` | ToastNotifications/Toast.xaml | Mới (đợt rà soát): Success/Info/Warning/Error/Fatal/Ask, xếp chồng `MaxCount`, tự ẩn + dừng khi rê chuột, nút hành động, vị trí, host theo cửa sổ hoặc màn hình, `In_ToastService` cho MVVM ([hướng dẫn](ToastNotifications/ReadMe.md)) |
| `PinBox` | `Control` | Boxes/Pin/PinBox.xaml | Nay đã biên dịch và merge; sửa phím, nạp lại ([hướng dẫn](Boxes/ReadMe.md)) |
| `AutoSuggestBox`, `RichTextBox` | `ItemsControl` / `RichTextBox` | Boxes/AutoSuggest, Boxes/RichText | [hướng dẫn](Boxes/ReadMe.md) |
| `TreeGrid`, `TreeGridItem`, `TreeGridExpander` | `TreeView` / `TreeViewItem` / `ToggleButton` | Datas/TreeGrids/TreeGrid.xaml | Viết lại (trước ném NotImplementedException): cây + cột `GridViewColumn`, `ChildrenPath`, `Indent` ([hướng dẫn](Datas/ReadMe.md)) |
| `ListView`, `ListViewItem`, `GridViewColumn`, `TreeViewItem` | WPF gốc | Datas/ListViews, Datas/TreeViews | [hướng dẫn](Datas/ReadMe.md) |
| `BreadcrumbBar`, `InfoBar`, `Snackbar` | `ItemsControl` / `ContentControl` | Bars/... | [hướng dẫn](Bars/ReadMe.md) |
| `Card`, `CardControl`, `CardExpander`, `CardColor` | `ContentControl` / `ButtonBase` / `Expander` / `Control` | Cards/... | [hướng dẫn](Cards/ReadMe.md) |
| `HyperlinkButton`, `AnchorButton`, `SplitButton` | `ui:Button` | Buttons/... | [hướng dẫn](Buttons/ReadMe.md) |
| `FlipClock`, `TimeBar` | `Control` | DateTimes/FlipClocks, DateTimes/TimeBars | [hướng dẫn](DateTimes/ReadMe.md) |
| `ProgressRing`, `Arc` | `Control` / `Shape` | Progress/Ring, Arcs | [ProgressRing](Progress/ReadMe.md), [Arc](Arcs/ReadMe.md) |
| `ThumbRate` | `Control` | ThumbRates/ThumbRate.xaml | [hướng dẫn](ThumbRates/ReadMe.md) |
| `CirclePanel`, `SimplePanel` | `Panel` | (không có XAML) | [hướng dẫn](Panels/ReadMe.md) |
| `ui:ScrollViewer` | `ScrollViewer` | Scrolls/ScrollViewers/ScrollViewer.xaml | Mới (của bạn): quán tính, xuyên cuộn; nay có style `DefaultUiScrollViewerStyle` ([hướng dẫn](Scrolls/ReadMe.md)) |
| `ui:TextBlock` | `TextBlock` | Texts/Blocks/TextBlock.xaml | `FontTypography` nay có tác dụng ([hướng dẫn](Texts/ReadMe.md)) |
| `VirtualizingWrapPanel`, `VirtualizingGridView`, `VirtualizingItemsControl` | `VirtualizingPanel` / `ListView` / `ItemsControl` | Virtualizings/... | [hướng dẫn](Virtualizings/ReadMe.md) |

### 2.7 Tài liệu từng control

Mỗi thư mục có `ReadMe.md` tiếng Việt, gồm: control là gì, `xmlns`, ví dụ XAML/C#, thuộc tính và sự kiện, khoá style và cách tuỳ biến, thay đổi.

| Nhóm | Control | File |
|---|---|---|
| Quy ước code | — | [../CODING_CONVENTIONS.md](../CODING_CONVENTIONS.md) |
| Thuộc tính gắn | `Element`, `PanelElement` | [Attachs/ReadMe.md](Attachs/ReadMe.md) |
| Arcs | `Arc` | [Arcs/ReadMe.md](Arcs/ReadMe.md) |
| Bars | `BreadcrumbBar`, `InfoBar`, `Snackbar`, style `StatusBar`/`ToolBar` | [Bars/ReadMe.md](Bars/ReadMe.md) |
| | `TitleBar` (+ `ui:Window`) | [Bars/TitleBars/ReadMe.md](Bars/TitleBars/ReadMe.md) |
| Borders | `ClientArea` | [Borders/ReadMe.md](Borders/ReadMe.md) |
| Boxes | mục lục + `AutoSuggestBox`, `PinBox`, `RichTextBox` | [Boxes/ReadMe.md](Boxes/ReadMe.md) |
| | `TextBox` / `PasswordBox` / `NumberBox` | [Text](Boxes/Text/Readme.md), [Password](Boxes/Password/Readme.md), [Number](Boxes/Number/Readme.md) |
| | `ComboBox`, `CheckComboBox`, `GridComboBox` / `CheckBox` | [Combo](Boxes/Combo/ReadMe.md), [Check](Boxes/Check/ReadMe.md) |
| Buttons | mục lục + `HyperlinkButton`, `AnchorButton`, `SplitButton` | [Buttons/ReadMe.md](Buttons/ReadMe.md) |
| | `Button` / `DropDownButton` / `RadioButton` | [Normal](Buttons/Normal/ReadMe.md), [DropDown](Buttons/DropDown/ReadMe.md), [Radio](Buttons/Radio/ReadMe.md) |
| Cards | `Card`, `CardControl`, `CardExpander`, `CardColor` | [Cards/ReadMe.md](Cards/ReadMe.md) |
| Datas | mục lục + `ListView`, `TreeView`, `TreeGrid` | [Datas/ReadMe.md](Datas/ReadMe.md) |
| | `DataGrid` | [Datas/DataGrids/ReadMe.md](Datas/DataGrids/ReadMe.md) |
| DateTimes | mục lục + `CalendarDatePicker`, `DatePicker`, `CalendarWithClock`, `ListClock`, `FlipClock`, `TimeBar` | [DateTimes/ReadMe.md](DateTimes/ReadMe.md) |
| | `DateTimePicker` / `Scheduletimeline` | [DateTimePickers](DateTimes/DateTimePickers/Readme.md), [Scheduletimelines](DateTimes/Scheduletimelines/ReadMe.md) |
| Flyouts | `Flyout` | [Flyouts/ReadMe.md](Flyouts/ReadMe.md) |
| Frames | style `Frame`, `Page` | [Frames/ReadMe.md](Frames/ReadMe.md) |
| Gravatars | `Gravatar` | [Gravatars/ReadMe.md](Gravatars/ReadMe.md) |
| Loadings | `Loading`, `LoadingScreen` | [Loadings/ReadMe.md](Loadings/ReadMe.md) |
| Panels | `CirclePanel`, `SimplePanel` | [Panels/ReadMe.md](Panels/ReadMe.md) |
| Progress | `ProgressRing` | [Progress/ReadMe.md](Progress/ReadMe.md) |
| ResponsiveGrids | `ResponsiveGrid` | [ResponsiveGrids/Readme.md](ResponsiveGrids/Readme.md) |
| Scrolls | `ui:ScrollViewer`, `PassiveScrollViewer`, `DynamicScrollViewer`, `DynamicScrollBar` | [Scrolls/ReadMe.md](Scrolls/ReadMe.md) |
| Separators / Sliders / ToolTips | style control gốc | [Separators](Separators/ReadMe.md), [Sliders](Sliders/ReadMe.md), [ToolTips](ToolTips/ReadMe.md) |
| Tabs | `TabControl`, `TabItem`, `TabView` | [Tabs/ReadMe.md](Tabs/ReadMe.md) |
| Texts | `ui:TextBlock`, style `TextBlock`/`Label`/`AccessText` | [Texts/ReadMe.md](Texts/ReadMe.md) |
| Themes | `ThemeManager`, khoá chủ đề | [Themes/ReadMe.md](Themes/ReadMe.md) |
| ThumbRates | `ThumbRate` | [ThumbRates/ReadMe.md](ThumbRates/ReadMe.md) |
| ToastNotifications | `Toast`, `ToastService` | [ToastNotifications/ReadMe.md](ToastNotifications/ReadMe.md) |
| Toggles | `ToggleSwitch` | [Toggles/ToggleSwitchs/ReadMe.md](Toggles/ToggleSwitchs/ReadMe.md) |
| TrayIcon | `TrayIcon`, `NotifyIcon` (cũ) | [TrayIcon/ReadMe.md](TrayIcon/ReadMe.md) |
| Virtualizings | `VirtualizingWrapPanel`, `VirtualizingGridView`, `VirtualizingItemsControl` | [Virtualizings/ReadMe.md](Virtualizings/ReadMe.md) |
| Windows | `Window`, `Dialog`, `MessageBox` | [Windows/ReadMe.md](Windows/ReadMe.md) |
| Icon | thư viện biểu tượng hợp nhất | [`Libraries/Icons/ReadMe.md`](../../Icons/ReadMe.md) |

Với TextBox và Button, gán biểu tượng bằng `ui:Element.Icon="fa:User"` (không cần `FontFamilyIcon`). TitleBar nhận Kind hoặc `Window.Icon` (ảnh).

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
| `TextBox` | `Text` (hai chiều), `Placeholder`, `ClearButtonEnabled`, `IsReadOnly`, `MaxLength`, `Keyboard`, **`Mask`, `PromptChar`**, `UnmaskedText`; sự kiện `TextChanged`, `Completed` | Placeholder là thuộc tính thường (WPF dùng `ui:Element.Placeholder`); `Filter` của WPF chưa có (WPF cũng chưa dùng) | Khung đầu tiên |
| `PasswordBox` | `Password` (hai chiều), `IsPasswordRevealed`, `RevealButtonEnabled`, **`PasswordChar`** | `PasswordChar` mặc định `'\0'` = ký tự che của nền tảng; đặt ký tự (ví dụ `'●'`) thì control tự che, suy ra phần sửa từ vị trí con trỏ (cần thử trên thiết bị) | Khung đầu tiên |
| `NumberBox` | `Value` (double?, hai chiều), `Minimum`, `Maximum`, `DecimalPlaces`, `SmallChange`, `LargeChange`, `SpinButtonPlacementMode`, `ValidationMode`, `NumberFormatter`; sự kiện `ValueChanged` | `Inline` = nút −/+ ngang, **`Compact` = cặp ▲/▼ nhỏ xếp dọc** (chưa tự mở rộng khi focus); chưa có AcceptsExpression | Khung đầu tiên |
| **`CheckBox`** | `IsChecked` (hai chiều), `Text`, `Command`; sự kiện `CheckedChanged`; hàm `Toggle()` | Chưa có trạng thái không xác định (ba trạng thái) | Mới, khung đầu tiên |
| **`ToggleSwitch`** | Kế thừa `Switch`: `IsToggled` (hai chiều), `Toggled` | Màu nền khi tắt do nền tảng quyết định | Mới, khung đầu tiên |
| **`ComboBox`** | `ItemsSource`, `SelectedItem`, `SelectedIndex` (hai chiều), `Placeholder`, `DisplayMemberPath`; sự kiện `SelectionChanged`; hàm `Open()` | Dựng trên `Picker` nên danh sách mở theo kiểu nền tảng; không gõ chữ được. `UseContellationControls()` bỏ gạch chân gốc trên Android; Windows/iOS chưa xử lý viền gốc | Mới, khung đầu tiên |

"Khung đầu tiên" nghĩa là:

- đã build được cho `net10.0-android` trên Linux (SDK 10.0.404);
- logic đã được kiểm tra bằng test tạm (net8.0);
- **chưa chạy trên thiết bị hay giả lập**, và chưa build iOS/MacCatalyst/Windows.

## 4. Khoá chủ đề chuẩn hoá

Tên khoá có trong `Contellation.Custom.Core.Themes.ThemeKeys`. Giá trị màu nằm ở `ThemePalette` (Core) và `Themes/Theme.Light.xaml`, `Themes/Theme.Dark.xaml`, `Themes/Theme.HighContrast.xaml` (WPF). Khi đổi màu phải sửa **cả hai nơi**.

- **WPF:** khoá chính là `SolidColorBrush`. Khoá kiểu `Color` tương ứng có trong `ThemeKeys.Colors`:
  - `...Brush...` đổi thành `...Color...`, ví dụ `ControlBorderBrush` → `ControlBorderColor`;
  - các khoá còn lại thêm hậu tố `Color`, ví dụ `ControlForeground` → `ControlForegroundColor`.
- **MAUI:** khoá chính và khoá `ThemeKeys.Colors` đều là `Color`.
- Luôn dùng `DynamicResource` (WPF) hoặc `SetDynamicResource` / `{DynamicResource}` (MAUI).

| Khoá | Ý nghĩa | Light | Dark | HighContrast |
|---|---|---|---|---|
| `AccentBrush` | Màu nhấn chính (accent). | `#FFFF6B6B` | `#FFFF6B6B` | `#FFFFFF00` |
| `AccentBrushLight` | Màu nhấn sáng hơn (hover). | `#FFFF8E8E` | `#FFFF8E8E` | `#FFFFFF66` |
| `AccentBrushDark` | Màu nhấn đậm hơn (pressed). | `#FFE04A4A` | `#FFE04A4A` | `#FFCCCC00` |
| `AccentForeground` | Màu chữ trên nền màu nhấn. | `#FFFFFFFF` | `#FFFFFFFF` | `#FF000000` |
| `ControlForeground` | Màu chữ mặc định của control. | `#FF2B2B2B` | `#FFF3F3F3` | `#FFFFFFFF` |
| `ControlForegroundSecondary` | Màu chữ phụ (mô tả, biểu tượng mờ). | `#FFA6A6A6` | `#FFB3B3B3` | `#FFE0E0E0` |
| `ControlPlaceholderForeground` | Màu chữ gợi ý (placeholder). | `#FFAAAAAA` | `#FF8A8A8A` | `#FFBFBFBF` |
| `ControlBackground` | Nền control. | `#FFFFFFFF` | `#FF2B2B2B` | `#FF000000` |
| `ControlBackgroundPointerOver` | Nền control khi rê chuột. | `#FFF0F0F0` | `#FF3A3A3A` | `#FF1A1A1A` |
| `ControlBackgroundPressed` | Nền control khi nhấn. | `#FFE0E0E0` | `#FF454545` | `#FF333333` |
| `ControlBorderBrush` | Viền control. | `#FFCCCCCC` | `#FF4A4A4A` | `#FFFFFFFF` |
| `ControlBorderBrushPointerOver` | Viền control khi rê chuột. | `#FFFF6B6B` | `#FFFF6B6B` | `#FFFFFF00` |
| `ControlBorderBrushFocused` | Viền control khi có focus. | `#FFFF6B6B` | `#FFFF6B6B` | `#FF00FFFF` |
| `ControlDisabledBackground` | Nền control khi bị vô hiệu. | `#FFF5F5F5` | `#FF262626` | `#FF000000` |
| `ControlDisabledForeground` | Chữ control khi bị vô hiệu. | `#FFAAAAAA` | `#FF6E6E6E` | `#FF3FF23F` |
| `ControlDisabledBorderBrush` | Viền control khi bị vô hiệu. | `#FFD0D0D0` | `#FF3A3A3A` | `#FF3FF23F` |
| `WindowBackground` | Nền cửa sổ / trang. | `#FFFFFFFF` | `#FF202020` | `#FF000000` |
| `WindowForeground` | Chữ mặc định của cửa sổ / trang. | `#FF2B2B2B` | `#FFF3F3F3` | `#FFFFFFFF` |
| `WindowBorderBrush` | Viền cửa sổ. | `#FF262E2F` | `#FF3A3A3A` | `#FFFFFFFF` |
| `TitleBarBackground` | Nền thanh tiêu đề. | `#FFA4DFE9` | `#FF2D3236` | `#FF000000` |
| `TitleBarAreaBackground` | Nền vùng chứa thanh tiêu đề. | `#FFD3E3FD` | `#FF212D3B` | `#FF000000` |
| `OverlayBrush` | Lớp phủ mờ phía sau hộp thoại. | `#80000000` | `#99000000` | `#CC000000` |
| `PopupBackground` | Nền popup / menu. | `#FFFFFFFF` | `#FF2B2B2B` | `#FF000000` |
| `PopupBorderBrush` | Viền popup / menu. | `#33000000` | `#FF4A4A4A` | `#FFFFFFFF` |
| `SeparatorBrush` | Đường kẻ phân cách. | `#FFE0E0E0` | `#FF3A3A3A` | `#FFFFFFFF` |
| `InfoBrush` | Màu thông tin (ControlAppearance.Info). | `#FF03A9F4` | `#FF03A9F4` | `#FF1AEBFF` |
| `SuccessBrush` | Màu thành công (ControlAppearance.Success). | `#FF4CAF50` | `#FF4CAF50` | `#FF3FF23F` |
| `CautionBrush` | Màu cảnh báo (ControlAppearance.Caution). | `#FFFF9800` | `#FFFF9800` | `#FFFFFF00` |
| `DangerBrush` | Màu nguy hiểm (ControlAppearance.Danger). | `#FFF44336` | `#FFF44336` | `#FFFF4D4D` |
| `ControlHighlightBackground` | Lớp sáng/tối nhẹ phủ lên khi rê chuột (ngày trong lịch, gạch chân mặc định). | `#14000000` | `#15FFFFFF` | `#33FFFFFF` |
| `ControlSelectionBrush` | Màu chọn / ngày hôm nay (vòng tròn trong lịch). | `#FF559CE4` | `#FF559CE4` | `#FF1AEBFF` |
| `ControlSelectionForeground` | Chữ trên nền màu chọn. | `#FFFFFFFF` | `#FFFFFFFF` | `#FF000000` |
| `ControlBorderBrushStrong` | Viền/đường kẻ đậm của ô nhập liệu. | `#FF2D3236` | `#FFB0B0B0` | `#FFFFFFFF` |
| `ControlFocusIndicatorBrush` | Gạch chân khi ô nhập liệu có focus. | `#FFABCFF2` | `#FF6CB4F5` | `#FFFFFF00` |
| `ControlSubtleBackground` | Nền nhẹ cho thanh phụ (chân hộp thoại). | `#0A000000` | `#0DFFFFFF` | `#1AFFFFFF` |
| `DataGridBorderBrush` | Viền và đường kẻ ô của DataGrid. | `#FF444444` | `#FF6E6E6E` | `#FFFFFFFF` |
| `DataGridRowAccent` | Màu hàng DataGrid khi rê chuột / đang chọn (đầu gradient). | `#FF7381F9` | `#FF4A56C7` | `#FF004C99` |
| `DataGridRowAccentDark` | Màu hàng DataGrid đang chỉnh sửa / chọn mất focus (cuối gradient). | `#FF211AA9` | `#FF1B1680` | `#FF003366` |
| `DataGridRowAccentHover` | Màu hàng DataGrid đã chọn khi rê chuột. | `#FF3843C4` | `#FF2E37A0` | `#FF0066CC` |
| `DataGridRowSelectedStart` | Đầu gradient hàng DataGrid được chọn (có focus). | `#77000000` | `#77FFFFFF` | `#66FFFFFF` |
| `DataGridRowSelectedEnd` | Cuối gradient hàng DataGrid được chọn (có focus). | `#FF808080` | `#FF5A5A5A` | `#FF404040` |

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

Quy ước đầy đủ: [`../CODING_CONVENTIONS.md`](../CODING_CONVENTIONS.md). Tóm tắt:

1. Mỗi control một thư mục: `<Nhóm>/<Tên>/<Tên>.cs` + `<Tên>.xaml` + `ReadMe.md`.
2. Static constructor gọi `DefaultStyleKeyProperty.OverrideMetadata(...)`.
   - Trong XAML có style khoá `DefaultXStyle`, hoặc `DefaultUiXStyle` khi trùng tên control WPF.
   - Thêm một style ngầm định `BasedOn` khoá đó, không thêm setter, không `OverridesDefaultStyle`.
3. Thêm `<Compile>`/`<Page>` vào `.projitems` và dòng merge vào `Generic/Contellation.xaml`.
4. Màu dùng `DynamicResource` với khoá chủ đề ở mục 4. Không dùng mã hex hay `Col_*` cho code mới.
5. Thuộc tính giá trị (Value, Text, Password, Date, ...) đặt `BindsTwoWayByDefault`. Đổi từ bên trong thì dùng `SetCurrentValue`.
6. `[TemplatePart]` khớp XAML.
   - `OnApplyTemplate` gỡ handler cũ và **không ném** khi thiếu part.
   - Không gỡ chính `Loaded`/`Unloaded` trong `Unloaded`.
7. Logic không phụ thuộc UI đặt trong `Contellation.Custom.Core` để MAUI dùng lại.
8. Tên:
   - interface mới dùng tiền tố `In_`;
   - trường private dùng `_camelCase`;
   - tham số dùng camelCase. Ghi chú cũ "tham số dùng tiền tố `_`" đã bỏ: xem lý do trong `CODING_CONVENTIONS.md` §3.1.
9. Mọi thay đổi code có comment "vì sao". `<summary>` viết tiếng Việt. Không dùng thư viện ngoài.

## 6. Việc còn lại (đề xuất, chưa làm)

Đã làm xong ở đợt này (xem lịch sử nhánh): đổi tên thư mục/tệp sai chính tả (namespace giữ nguyên), chuyển DataGrid/Calendar/DatePicker/MessageBox và các ô nhập sang khoá chủ đề,
bộ màu HighContrast, Mask/PasswordChar/Compact/CheckBox/ToggleSwitch/ComboBox cho MAUI, giảm cảnh báo nullable (còn lại ở dưới).

- Đã thêm `XmlnsDefinition` (`http://schemas.contellation.com/wpf`) cho `Contellation.Custom.Controls`. Còn lại: cân nhắc đổi tên các control trùng tên WPF (ví dụ `UiButton`), và `XmlnsDefinition` cho Interactivity (đang vướng lớp trùng tên giữa 3 namespace).
- Cân nhắc đổi namespace cho khớp tên thư mục mới (`...Controls.Boxs.*` → `...Controls.Boxes.*`): cần `[Obsolete]`/`TypeForwardedTo` và sửa `xmlns` ở ứng dụng, nên chưa làm.
- Theme hoá nốt màu viền của `Button` theo `Appearance`.
- Cảnh báo nullable còn lại: khoảng 240 (chủ yếu CS8603/CS8625/CS8600/CS8601 trong `Datas/DataGrids`, `Helpers/Icon`; mã Dragablz đã gỡ). Đợt này đã xử lý các nhóm máy móc (trường/thuộc tính/sự kiện không khởi tạo, tham số `sender` của handler).
- MAUI: thêm control (DatePicker, DataGrid, ...); Compact tự mở rộng khi focus; xử lý viền gốc của `ComboBox` trên Windows/iOS; build iOS/MacCatalyst trên macOS và Windows target trên Windows; thử trên thiết bị/giả lập.
- Đưa phép tính breakpoint của `ResponsiveGrid` và logic lọc DataGrid sang Core nếu MAUI cần.
- Hai thư viện Icon cũ (`Contellation.Custom.Icons`, `Helpers/Icon`, ...) đã được gộp thành `Contellation.Icons` (xem [`Libraries/Icons/ReadMe.md`](../../Icons/ReadMe.md)). Font Awesome Pro đã gỡ khỏi repo; các khoá `FontAwesome_*` trong `Generic/FontFamily.xaml` dùng font Free từ `Contellation.Icons.Wpf` (khoá `*_Pro` đã bỏ).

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
