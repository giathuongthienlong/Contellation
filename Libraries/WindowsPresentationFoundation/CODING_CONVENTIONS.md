# Quy ước viết code — thư viện WPF Contellation

Áp dụng cho mọi project trong `Libraries/WindowsPresentationFoundation`. Các project này là shared project (`.projitems`) gộp thành **một** assembly `Contellation.Custom`.

- Code mới phải theo đúng tài liệu này.
- Code cũ được sửa dần. Khi sửa, chỉ đổi tên những gì **an toàn**: thành viên `private`/`internal`. API `public` thì giữ tên cũ làm alias `[Obsolete]` (mục 3.4).

> Thư mục ví dụ dưới đây viết tắt: `C/` = `Contellation.Custom.Controls/`.

---

## 1. Nguyên tắc chung

1. **Mọi thay đổi code đều có comment giải thích *vì sao*.** Áp dụng cho code thêm, sửa hay xoá, ví dụ `// Sửa: ... vì ...`. Riêng code bị xoá thì để lại một dòng comment ở chỗ cũ: đã xoá gì và vì sao. Tài liệu (`.md`) không cần comment.
2. **Không dùng thư viện ngoài.** Mọi thứ viết trong repo: icon dùng `Contellation.Icons`, behavior dùng `Contellation.Custom.Interactivities`, khay hệ thống dùng `TrayIcon`, Gravatar dùng `GravatarImageCache`, ...
   - Nếu bắt buộc phải dùng tạm, ghi rõ trong ReadMe: lý do, phạm vi và **kế hoạch thay bằng code nội bộ**.
3. **Comment và `<summary>` viết tiếng Việt.** Không bắt buộc bổ sung lại doc tiếng Anh cũ đã bị gỡ.
4. **Không đổi hành vi ngầm.** Thay đổi nào làm khác giao diện hay hành vi mặc định phải ghi trong comment và trong ReadMe của control (mục "Thay đổi").
5. Bật `Nullable` và `ImplicitUsings`. Global using đã có `System.Windows` và `System.Windows.Media`.

## 2. Thư mục và file

| Quy tắc | Ví dụ |
|---|---|
| Thư mục = nhóm tính năng; mỗi control một thư mục con | `C/Boxes/Pin/PinBox.cs` + `PinBox.xaml` |
| Một kiểu `public` mỗi file, tên file = tên kiểu | `ToastInfo.cs`, `ToastService.cs` |
| Lớp lớn tách bằng `partial`, tên file `Lớp.PhầnViệc.cs` | `Window.Tray.cs`, `DataGrid.Features.cs` |
| Enum, interface, struct đặt ở project riêng, theo nhóm control | `Contellation.Custom.Enums/Control/ToastNotification/ToastPosition.cs` |
| Mỗi file `.cs` phải có `<Compile>` trong `.projitems`; mỗi `.xaml` có `<Page>` **và** được merge trong `C/Generic/Contellation.xaml` | thiếu một trong hai thì control không có style |
| Mỗi thư mục control (hoặc nhóm) có `ReadMe.md` tiếng Việt | mục 8 |

## 3. Đặt tên

### 3.1 C#

| Thành phần | Kiểu chữ | Ví dụ |
|---|---|---|
| Lớp, struct, enum, phương thức, thuộc tính, sự kiện | PascalCase | `Toast`, `ShowGlobal`, `Closed` |
| Interface mới | tiền tố `In_` + PascalCase | `In_ToastService`, `In_Gravatar` |
| Trường `private` (kể cả `static`) | `_camelCase` | `_timer`, `_isClosing` |
| Hằng `const`, `static readonly` công khai | PascalCase | `MaxCount`, `DefaultPosition` |
| Tham số, biến cục bộ | camelCase, **không** dùng `_` | `message`, `duration` |
| Template part | `PART_` + PascalCase, khai báo `[TemplatePart]` và hằng `private const string ElementXxx` | `PART_ButtonClose` |
| Phương thức callback DP | `OnXxxChanged`, `CoerceXxx`, `IsValidXxx` | `OnTokenChanged` |

- Interface cũ tên `I...` (`IDialogResultable`, `INotifyIconService`, ...) **giữ nguyên**: đổi tên interface public sẽ làm hỏng lớp cài đặt ở ứng dụng.
- **Đổi so với ghi chú cũ:** trước đây có ghi "tham số dùng tiền tố `_`". Thực tế gần như toàn bộ code dùng camelCase, và `_` đã dành cho trường private, dùng cho cả hai sẽ lẫn. Vì vậy chuẩn hoá về camelCase.
- Đợt chuẩn hoá này đã đổi 35 trường private sang `_camelCase` (DataGrid, DataGridColumn, Filter, NotifyIcon, Scheduletimeline, Interactivity, ...).
  - Còn khoảng 50 trường trùng tên tham số hoặc biến cục bộ (kiểu `this.name = name`). Script không đổi tự động các trường này để tránh đổi nhầm; sửa tay khi chạm tới file.
- Đợt hoàn tất: đổi nốt các trường còn lại bằng Roslyn (đổi theo symbol nên không nhầm với tham số/biến cục bộ trùng tên): 109 trường private sang `_camelCase`, gồm cả trường `static`/`static readonly` private và 5 trường tiền tố `s_` (`s_panels` → `_panels`, ...). `this.x = x` → `_x = x`.
  - Không đổi: trường DP `XxxProperty` / `XxxPropertyKey` (theo quy tắc 3.2), hằng `private const` (PascalCase như hằng), thuộc tính private (PascalCase), trường `protected` (lớp con bên ngoài có thể dùng).
  - Tham số còn tiền tố `_` (17 tham số ở ThemeManager, TitleBar, Window và 2 lambda `_1`) đã đổi sang camelCase.
  - 5 hàm `private async void` không phải event handler (DataGrid, DynamicScrollViewer) đổi sang `async Task`; chỗ gọi ghi `_ =`.

### 3.2 Dependency property, routed event

- **DP:** trường `public static readonly DependencyProperty XxxProperty`, và thuộc tính CLR `Xxx` chỉ gọi `GetValue`/`SetValue`, không thêm logic.
- **DP chỉ đọc:** dùng `private static readonly DependencyPropertyKey XxxPropertyKey` cùng `public static readonly DependencyProperty XxxProperty = XxxPropertyKey.DependencyProperty`. Setter của thuộc tính CLR là `private`.
- **Attached:** đặt tên `XxxProperty` và viết cặp `GetXxx(DependencyObject)` / `SetXxx(DependencyObject, value)`.
- **Routed event:** trường `XxxEvent` và sự kiện CLR `Xxx`, dùng `add { AddHandler(...) } remove { RemoveHandler(...) }`.

### 3.3 Khoá resource (XAML)

| Loại | Khoá | Ghi chú |
|---|---|---|
| Style mặc định của control `ui:X` | `DefaultXStyle` | `DefaultToastStyle`, `DefaultPinBoxStyle` |
| Khi `X` trùng tên control WPF gốc | `DefaultUiXStyle` | `DefaultUiButtonStyle`, `DefaultUiWindowStyle`, `DefaultUiListViewStyle` |
| Style cơ sở để style khác kế thừa (nếu cần) | `XBaseStyle` | `ToastBaseStyle`, `PinBoxBaseStyle` |
| Style có khoá cho control **WPF gốc** | `DefaultXStyle` | `DefaultButtonStyle` (cho `Button`) |
| Biến thể | `XyzStyle` mô tả công dụng | `ToastIconButtonStyle`, `LoadingRingStyle` |
| Màu, brush | `C_` (màu đặc) / `Col_` (màu pha) + tên ngữ nghĩa + hậu tố `Color`/`Brush` | `C_TextPrimaryBrush`, `C_AccentColor`, `Col_OverlayBrush` (xem mục 3.5) |

- Khoá cũ không đúng mẫu (`UiScrollViewer`, `ListViewStyle`, `SchedulesTimeLineStyle`, `DialogBaseStyle`, ...) **vẫn giữ**. Đợt này chỉ *thêm* khoá chuẩn trỏ tới chúng, nên style của ứng dụng đang `BasedOn` khoá cũ không hỏng.

### 3.4 Đổi tên API công khai

```csharp
// Đổi tên: GrowlParent → IsDefaultHost (tên cũ khó hiểu). Giữ tên cũ để không vỡ code/XAML đang dùng.
[Obsolete("Dùng Toast.IsDefaultHost.")]
public static readonly DependencyProperty GrowlParentProperty = IsDefaultHostProperty;
```

- Giữ alias ít nhất một phiên bản và ghi vào mục "Breaking changes / Thay đổi" của ReadMe.
- Không đổi namespace hay di chuyển kiểu public chỉ để khớp tên thư mục: sẽ phải sửa `xmlns` ở mọi ứng dụng. Nếu thật sự cần, dùng `TypeForwardedTo` như `Contellation.Custom/Properties/TypeForwards.cs`.

### 3.5 Khoá màu (bảng màu chuẩn)

Thêm ở pt56u, khi gộp mọi màu về một bảng màu chuẩn. Bảng đầy đủ: [`C/Themes/ReadMe.md`](Contellation.Custom.Controls/Themes/ReadMe.md).

| Quy tắc | Ví dụ |
|---|---|
| `C_` = màu **đặc**: alpha = FF, phủ kín nền bên dưới | `C_SurfaceBackgroundBrush`, `C_TextPrimaryBrush` |
| `Col_` = màu **pha**: alpha < FF hoặc lớp phủ, trộn với nền bên dưới | `Col_OverlayBrush`, `Col_FillHoverBrush`, `Col_StrokeSubtleBrush` |
| Mỗi màu có **hai khoá**: hậu tố `Color` (`System.Windows.Media.Color`) và `Brush` (`SolidColorBrush`) | `C_AccentColor` cho `GradientStop`/`ColorAnimation`/`DropShadowEffect`; `C_AccentBrush` cho `Background`/`Foreground` |
| Tên là **công dụng**, không bao giờ là mã hex | `C_TextSecondary`, không phải `C_6E6E6E` |
| C# dùng hằng `ColorKeys` + `ColorKeys.BrushKey(...)`/`ColorKeys.ColorKey(...)` | `SetResourceReference(BackgroundProperty, ColorKeys.BrushKey(ColorKeys.PopupBackground))` |
| Màu biến thể theo trạng thái dùng hậu tố `Hover`/`Pressed`/`Subtle`/`Strong`/`Disabled` | `C_AccentHover`, `C_SurfacePressed`, `Col_ErrorSubtle` |

- **Phân biệt với bảng cũ:** khoá hex cũ (`Col_FFFFFF`, `C_000000`, ...) dùng tiền tố để nói **kiểu** (`Col_` = Brush, `C_` = Color). Bảng mới dùng tiền tố để nói **đặc hay pha**, và hậu tố để nói kiểu. Tên mới luôn có chữ (tên ngữ nghĩa) nên không trùng khoá hex cũ.
- Khoá cũ (khoá hex và khoá ngữ nghĩa cũ như `ControlForeground`, `AccentBrush`) **vẫn giữ** làm alias [Obsolete] trong `Themes/Theme.*.xaml`, có giá trị theo từng chủ đề. Code mới **không** dùng chúng.
- Ba file `Themes/Theme.Light/Dark/HighContrast.xaml` phải có **cùng tập khoá** (cùng thứ tự cho dễ so), khớp danh sách trong `Themes/ColorKeys.cs`. Thêm/bớt màu thì sửa cả bốn file trong cùng một commit; thiếu khoá ở một bản thì khi đổi sang bản đó control sẽ giữ màu của bản trước.
- HighContrast lấy màu từ `SystemColors` (`<x:Static Member="SystemColors.WindowTextColor" />`).
- Thêm màu riêng của ứng dụng: theo cùng quy tắc `C_`/`Col_`. Đổi màu lúc chạy bằng `ThemeManager.SetColor`, không ghi đè thẳng vào dictionary chủ đề.

## 4. Namespace

- Control dùng chung một namespace `Contellation.Custom.Controls`, **không** theo thư mục. Nhờ vậy XAML chỉ cần một `xmlns:ui`.
- `xmlns` trong ứng dụng, chọn một trong hai cách:
  ```xml
  xmlns:ui="http://schemas.contellation.com/wpf"                                   <!-- mới, ngắn -->
  xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom" <!-- cũ, vẫn dùng được -->
  xmlns:icons="http://schemas.contellation.com/icons"
  ```
- XAML **bên trong** thư viện luôn dùng `clr-namespace:` không kèm `assembly=`. WPF không cho dùng `XmlnsDefinition` của chính assembly đang biên dịch.
- Enum ở `Contellation.Custom.Enums.Control`, interface ở `Contellation.Custom.Interfaces.Control`, struct ở `Contellation.Custom.Structs`.
- **Ngoại lệ đã biết, chưa sửa vì sẽ vỡ API:**
  - `Interactivities/Medias/TransitionEffect.cs` khai báo namespace `Contellation.Custom.Interactivities`, khác thư mục `Medias`. Giữ nguyên.
  - Chưa có `XmlnsDefinition` cho Interactivity. Ba namespace `Interactivities`, `Events.Interactivity` và `Extensions.Interactivity` có lớp trùng tên (`Behavior`, `TriggerBase`, `TriggerAction`, `EventTriggerBase`, `TargetedTriggerAction`), nên gộp vào một URI sẽ mơ hồ. Tiếp tục dùng `clr-namespace`.
  - Một số kiểu có namespace con riêng: `...Controls.DateTimes.TimeBar`, `...Controls.Datas.DataGrids.Generic`, `...Controls.Trays.Internal`, ...
  - Lớp `Contellation.Custom.Controls.ScrollViewer` **che** `System.Windows.Controls.ScrollViewer` trong toàn bộ namespace `Controls`. Trong code thư viện, khi cần ScrollViewer gốc phải viết đủ `System.Windows.Controls.ScrollViewer`.

## 5. Mẫu một control

```csharp
namespace Contellation.Custom.Controls
{
    /// <summary>Mô tả ngắn bằng tiếng Việt.</summary>
    [TemplatePart(Name = ElementButtonClose, Type = typeof(ButtonBase))]
    public class MyControl : Control
    {
        private const string ElementButtonClose = "PART_ButtonClose";
        private ButtonBase? _buttonClose;

        static MyControl()
        {
            // Bắt buộc: để WPF tìm style TargetType="{x:Type ui:MyControl}" thay vì style của lớp cha.
            DefaultStyleKeyProperty.OverrideMetadata(typeof(MyControl), new FrameworkPropertyMetadata(typeof(MyControl)));
        }

        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value), typeof(double), typeof(MyControl),
            new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged, CoerceValue),
            IsValidValue);

        public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((MyControl)d).UpdateVisual();
        private static object CoerceValue(DependencyObject d, object value) => Math.Max(0d, (double)value);
        private static bool IsValidValue(object value) => value is double v && !double.IsNaN(v);

        public override void OnApplyTemplate()
        {
            // Gỡ handler của template cũ trước khi lấy part mới (template có thể được áp lại nhiều lần).
            if (_buttonClose != null) _buttonClose.Click -= ButtonClose_Click;
            base.OnApplyTemplate();
            _buttonClose = GetTemplateChild(ElementButtonClose) as ButtonBase;
            // Part thiếu thì bỏ qua, không ném Exception: người dùng có thể tự viết template rút gọn.
            if (_buttonClose != null) _buttonClose.Click += ButtonClose_Click;
        }
        // ...
    }
}
```

Quy tắc đi kèm:

- **`DefaultStyleKey` bắt buộc** với mọi lớp `Control` có XAML riêng. Lớp dùng lại style của lớp cha thì override về kiểu cha, ví dụ `TabView` → `typeof(TabControl)`.
  - Không cần với `Panel`, presenter, lớp `abstract`, hoặc lớp không có XAML.
  - Lớp kế thừa control WPF gốc mà không đặt `DefaultStyleKey` vẫn nhận được style ngầm định nếu style có `TargetType` đúng kiểu `ui:X`, như `ui:ScrollViewer` và `ui:TextBlock`. Nhưng khi không có style đó, nó sẽ rơi về giao diện Windows mặc định.
- Thuộc tính người dùng hay binding hai chiều (`Value`, `Text`, `SelectedXxx`, `IsOpen`, ...) đặt `BindsTwoWayByDefault`.
- Đổi giá trị DP từ bên trong control thì dùng `SetCurrentValue`, không dùng `SetValue`, để không phá binding của người dùng. Trả về mặc định thì dùng `ClearValue`.
- `OnApplyTemplate`:
  - gỡ handler cũ;
  - **chịu được part thiếu**: không `throw`;
  - `[TemplatePart]` khớp tên và kiểu trong XAML.
- `Loaded`/`Unloaded`:
  - **Không** gỡ chính handler `Loaded`/`Unloaded` trong `Unloaded`. Control được nạp lại (đổi tab, đổi trang) sẽ không khởi tạo lại.
  - Gỡ handler của đối tượng ngoài (timer, sự kiện tĩnh) trong `Unloaded`, rồi gắn lại trong `Loaded`.
- Code chạy từ luồng khác phải chuyển về UI bằng `Dispatcher` (xem `Toast.RunOnUi`).
- Không để `async void` ngoài event handler. Nếu bắt buộc phải dùng, bọc `try/catch` hoặc bảo đảm không ném.
- Không để lại `throw new NotImplementedException()` trong control public: hoặc cài đặt, hoặc đánh dấu `[Obsolete]` và ghi trong ReadMe.

## 6. XAML

```xml
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:controls="clr-namespace:Contellation.Custom.Controls"
                    xmlns:icons="http://schemas.contellation.com/icons">

    <Style x:Key="DefaultMyControlStyle" TargetType="{x:Type controls:MyControl}">
        <Setter Property="Foreground" Value="{DynamicResource C_TextPrimaryBrush}" />
        <Setter Property="Background" Value="{DynamicResource C_SurfaceBackgroundBrush}" />
        <Setter Property="Template"> ... </Setter>
    </Style>

    <!-- Style ngầm định: chỉ BasedOn style có khoá, không thêm setter. -->
    <Style BasedOn="{StaticResource DefaultMyControlStyle}" TargetType="{x:Type controls:MyControl}" />
</ResourceDictionary>
```

1. Mỗi control có cặp **style có khoá `DefaultXStyle`** và **style ngầm định `BasedOn` nó**. Muốn tuỳ biến thì `BasedOn="{StaticResource DefaultXStyle}"`.
2. **Không đặt `OverridesDefaultStyle=True`** trong style ngầm định, hay trong bất kỳ style nào nằm trong chuỗi `BasedOn` của nó: control sẽ mất template khi khởi tạo.
3. **Không tự áp style ngầm định cho control WPF gốc** (`Button`, `TextBox`, `ScrollViewer`, ...). Thư viện chỉ cung cấp style có khoá, ví dụ `DefaultButtonStyle`.
4. **Màu:** luôn dùng `{DynamicResource C_…Brush}` / `{DynamicResource Col_…Brush}` (bảng màu chuẩn, mục 3.5) để đổi được Light/Dark/HighContrast/Theo Windows và màu tuỳ biến.
   - Không viết mã hex hay tên màu (`White`, `Gray`, ...) trong template; cả màu bóng đổ cũng dùng `C_ShadowColor`.
   - Không dùng khoá cũ (khoá hex `Col_FFFFFF`/`C_000000`, khoá `ControlForeground`/`AccentBrush`, ...) cho code mới: chúng chỉ còn là alias để ứng dụng cũ không vỡ.
   - Ngoại lệ: `Transparent`; màu chỉ dùng làm mặt nạ `OpacityMask` (WPF chỉ đọc alpha) như `Fill="Black"` của Gravatar.
5. **Icon:** dùng `<icons:Icon Kind="fa:CircleCheck" />` hoặc `ui:Element.Icon="fa:User"`, với Kind là chuỗi `bộ:Tên`. Không dùng glyph font hay `Geometry` hard-code cho icon mới.
6. Mọi khoá dùng trong XAML phải tồn tại sau khi merge `Generic/Contellation.xaml`.
7. Comment XAML (`<!-- ... -->`) giải thích vì sao khi thêm, sửa hay xoá, giống code C#.
8. Behavior và trigger tương tác dùng `Contellation.Custom.Interactivities` (`clr-namespace`), không dùng `System.Windows.Interactivity` hay `Microsoft.Xaml.Behaviors`.

## 7. MVVM và API tĩnh

- Control có API tĩnh tiện dụng (ví dụ `Toast.Success(...)`) thì cũng cung cấp **interface + lớp dịch vụ** để ViewModel nhận qua DI và test được, ví dụ `In_ToastService` / `ToastService`.
- Thao tác người dùng có cả **sự kiện** lẫn **`ICommand` + `CommandParameter`** (ví dụ `ActionCommand`, `LoadMoreCommand`, `PageChangedCommand`).

## 8. ReadMe của control

Mỗi `ReadMe.md` (tiếng Việt) có các phần:

1. Control là gì và khi nào dùng;
2. `xmlns`;
3. ví dụ XAML và ví dụ C#;
4. bảng thuộc tính và sự kiện chính;
5. khoá style mặc định và cách tuỳ biến (`BasedOn`);
6. thay đổi so với bản cũ, nếu có.

Mục lục chung nằm ở `C/ReadMe.md`.

## 9. Kiểm tra trước khi đẩy code

```bash
# build (Linux cần EnableWindowsTargeting; trên Windows không cần)
dotnet build Contellation.WPF.slnf -p:EnableWindowsTargeting=true   # 0 lỗi
```

- Cần đạt **0 lỗi**.
- Không thêm cảnh báo mới ở file mình sửa.
- Mọi file mới đã có trong `.projitems`; mọi `.xaml` đã merge.
- Mọi khoá resource tồn tại.
- Không có `OverridesDefaultStyle` trong chuỗi style ngầm định.
