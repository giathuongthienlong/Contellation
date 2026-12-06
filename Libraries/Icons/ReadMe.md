# Contellation.Icons — thư viện biểu tượng hợp nhất

Một thư viện biểu tượng dùng chung cho **WPF**, **MAUI** (và Blazor/API qua phần Core), gộp từ hai thư viện cũ (nhóm Font Awesome/Material và nhóm Fluent "Symbol") thành một API duy nhất.

- **6 bộ biểu tượng, hơn 20.000 biểu tượng**, mọi bộ đều dùng cùng cách viết `Kind="tiền_tố:Tên"`.
- Màu và cỡ chữ **theo phần tử cha** nên tự đổi theo giao diện sáng/tối của control; chỉ đặt `Size` khi muốn cỡ riêng.
- Chỉ dùng font **có giấy phép cho phép đưa vào repo công khai** (xem [Giấy phép](#7-giấy-phép)).

## 1. Cấu trúc

| Project | Target | Nội dung |
|---|---|---|
| [`Contellation.Icons.Core`](Contellation.Icons.Core/) | `netstandard2.0` | Không phụ thuộc UI: enum biểu tượng, `IconGlyph`, `IconSet`, `IconCatalog` (tra tên), `IconFontInfo` |
| [`Contellation.Icons.Wpf`](Contellation.Icons.Wpf/) | `net6.0-windows` | `Icon` (control), `{icons:Icon}`, `IconText`, `IconRenderer`, `IconFonts`; nhúng font vào assembly |
| [`Contellation.Icons.Maui`](Contellation.Icons.Maui/) | `net10.0-android` (+ Windows trên Windows, + iOS/Mac Catalyst trên macOS) | `UseContellationIcons()`, `{icons:Icon}` trả về `ImageSource` |
| [`Fonts/`](Fonts/) | — | Cả 6 font dạng nén `.ttf.gz.b64` + hướng dẫn |
| [`ThirdPartyLicenses/`](ThirdPartyLicenses/) | — | Giấy phép và ghi nhận nguồn |

`Contellation.Custom` (control WPF) đã tham chiếu `Contellation.Icons.Wpf`, nên ứng dụng tham chiếu `Contellation.Custom` dùng được biểu tượng ngay. Có thể tham chiếu riêng `Contellation.Icons.Wpf` / `Contellation.Icons.Maui` mà không cần cả thư viện control.

## 2. Các bộ biểu tượng

| `IconSet` | Tiền tố chấp nhận | Enum | Số biểu tượng | Font | Gợi ý dùng |
|---|---|---|---|---|---|
| `FontAwesomeSolid` | `fa`, `fas`, `fa-solid` | `FontAwesomeIcon` | 1.390 (nét đặc) | Font Awesome 6 Free Solid | Biểu tượng chung, đầy đủ nhất |
| `FontAwesomeRegular` | `far`, `fa-regular` | `FontAwesomeIcon` | 163 (nét viền) | Font Awesome 6 Free Regular | Bản viền của một số biểu tượng (không có thì tự dùng Solid) |
| `FontAwesomeBrands` | `fab`, `fa-brands` | `FontAwesomeIcon` | 484 logo | Font Awesome 6 Brands | GitHub, Facebook, Google... |
| `MaterialDesign` | `mdi`, `material` | `MaterialDesignIcon` | 7.447 | Material Design Icons 7.4.47 | Phong cách Material, rất nhiều biểu tượng nghiệp vụ |
| `FluentRegular` | `fluent`, `fluent-regular` | `FluentRegularIcon` | 9.234 | Fluent System Icons Regular | Phong cách Windows 11, nét viền |
| `FluentFilled` | `fluent-filled`, `fluentfilled` | `FluentFilledIcon` | 9.234 | Fluent System Icons Filled | Bản tô đặc của Fluent |

Ghi chú:

- Tên Fluent có **hậu tố kích thước** (`Home16`, `Home20`, `Home24`, `Home28`, `Home32`, `Home48`): chọn kích thước gần nhất với cỡ hiển thị để nét đẹp nhất.
- Font Awesome: logo thương hiệu tự dùng bộ Brands (`fa:Github` ra logo GitHub); `far:Heart` ra bản viền, `far:Plus` (không có bản viền) tự dùng Solid. Tên cũ của Font Awesome 5 và bí danh (`Home`, `Add`, `Vcard`...) vẫn dùng được.
- Tra tên nhanh: [fontawesome.com/search?o=r&m=free](https://fontawesome.com/search?o=r&m=free), [pictogrammers.com/library/mdi](https://pictogrammers.com/library/mdi/), [react.fluentui.dev/?path=/docs/icons-catalog--docs](https://react.fluentui.dev/?path=/docs/icons-catalog--docs). Trong code dùng `IconCatalog.GetNames(IconSet.X)` để lấy toàn bộ tên (ví dụ làm trình chọn biểu tượng).

## 3. Cú pháp chuỗi `Kind`

```
tiền_tố:Tên        fa:Star   fa:arrow-left   far:Heart   fab:Github
                   mdi:AccountCircle   fluent:Home24   fluent-filled:Home24
tiền_tố.Tên        fa.Star           (dấu chấm cũng được)
Tên                Home24            (không tiền tố: dò theo Font Awesome → Material → Fluent Regular → Fluent Filled)
```

- **Không phân biệt hoa thường** và bỏ qua `-`, `_`: `fa:arrow-left` = `fa:ArrowLeft` = `FA:arrowleft`.
- Nên **ghi tiền tố** để rõ nghĩa và tránh trùng tên giữa các bộ.
- Chuỗi rỗng = không vẽ gì. Tên sai: mặc định ghi cảnh báo vào Output/Trace và không vẽ (không làm sập giao diện). Khi phát triển có thể bật `IconFonts.ThrowOnUnknownIcon = true;` (WPF) để nhận lỗi ngay.
- Có thể dùng thay chuỗi: enum (`{x:Static icons:FontAwesomeIcon.Gear}`) hoặc `IconGlyph`.

## 4. Dùng trong WPF

### 4.1 Khai báo namespace

```xml
xmlns:icons="http://schemas.contellation.com/icons"
```

(Hoặc `xmlns:icons="clr-namespace:Contellation.Icons;assembly=Contellation.Icons.Wpf"`.)

### 4.2 Control `Icon`

```xml
<icons:Icon Kind="fa:Star"/>
<icons:Icon Kind="mdi:AccountCircle" Size="24" Foreground="Orange"/>
<icons:Icon Kind="fluent:Home24" Size="24"/>
<icons:Icon Kind="fab:Github" Size="32"/>
<icons:Icon Kind="{x:Static icons:FontAwesomeIcon.Gear}"/>
<icons:Icon Kind="{Binding IconName}"/>                      <!-- binding chuỗi "fa:Star" -->

<!-- Hiệu ứng -->
<icons:Icon Kind="fa:Spinner" Spin="True" SpinDuration="1.2"/>
<icons:Icon Kind="fa:ArrowRight" Rotation="45" Flip="Horizontal"/>

<!-- Trong Button: màu chữ và cỡ chữ kế thừa từ Button -->
<Button>
  <StackPanel Orientation="Horizontal">
    <icons:Icon Kind="fa:FloppyDisk"/>
    <TextBlock Text="Lưu" Margin="6,0,0,0"/>
  </StackPanel>
</Button>
```

| Thuộc tính | Kiểu | Mặc định | Ý nghĩa |
|---|---|---|---|
| `Kind` | `object` | rỗng | Chuỗi `"fa:Star"`, `IconGlyph` hoặc enum biểu tượng |
| `Size` | `double` | `NaN` | Kích thước px. `NaN` = theo `FontSize` kế thừa (biểu tượng to bằng chữ bên cạnh) |
| `Foreground` | `Brush` | kế thừa | Màu (kế thừa từ cha như chữ) |
| `Spin` / `SpinDuration` | `bool` / giây | `false` / `1` | Quay liên tục |
| `Rotation` | độ | `0` | Góc xoay cố định |
| `Flip` | `IconFlip` | `None` | `Horizontal`, `Vertical`, `Both` |
| `Glyph` | `IconGlyph` (chỉ đọc) | — | Biểu tượng đã phân tích |

Mọi biểu tượng rộng tối thiểu bằng cỡ chữ (1 em) nên đặt cạnh nhau trong menu/danh sách vẫn thẳng hàng.

### 4.3 `{icons:Icon ...}` — một markup extension cho mọi nơi

Tự trả về đúng kiểu theo thuộc tính đích:

```xml
<Button Content="{icons:Icon fa:Plus}"/>                                   <!-- Content → control Icon -->
<Image Source="{icons:Icon mdi:Account, Size=32, Foreground=Orange}"/>     <!-- ImageSource -->
<Path Data="{icons:Icon fluent:Home24, Size=20}" Fill="Black"/>            <!-- Geometry -->
<TextBlock FontFamily="{icons:Icon fa:Star}" Text="{icons:Icon fa:Star}"/> <!-- FontFamily + chuỗi ký tự -->
<MenuItem Header="Mở" Icon="{icons:Icon fa:FolderOpen}"/>
```

Không dùng `{icons:Icon}` trong `Setter.Value` của Style (chỉ có một thể hiện dùng chung): đặt `<icons:Icon>` trong `ControlTemplate`/`DataTemplate`.

### 4.4 Chèn biểu tượng vào giữa chữ

```xml
<TextBlock icons:IconText.Text="Lưu :fa.FloppyDisk: hoặc :mdi.Close: huỷ"/>
```

`:tên:` (tiền tố viết bằng dấu chấm: `:fa.Star:`, `:fluent.Home24:`). Đoạn không phải biểu tượng (ví dụ giờ `12:30:45`) được giữ nguyên.

### 4.5 Vẽ trong code

```csharp
using Contellation.Icons;

IconGlyph glyph = FontAwesomeIcon.Star;               // chuyển ngầm từ enum
IconGlyph other = IconGlyph.Parse("mdi:AccountCircle");

ImageSource? image = glyph.ToImageSource(Brushes.Gold, size: 24);   // cho Image, cửa sổ, khay hệ thống
Geometry? geometry = glyph.ToGeometry(size: 24);                    // cho Path
var icon = new Icon("fa:Star") { Size = 20 };                       // control trong code

FontFamily family = IconFonts.GetFontFamily(glyph.Set);             // tự gán vào TextBlock
string text = glyph.Text;
```

## 5. Dùng trong MAUI

```csharp
// MauiProgram.cs
builder.UseMauiApp<App>()
       .UseContellationIcons();             // đăng ký 6 font; hoặc .UseContellationIcons(IconSet.MaterialDesign, IconSet.FontAwesomeSolid)
```

```xml
xmlns:icons="http://schemas.contellation.com/icons"

<Image Source="{icons:Icon fa:Star, Size=32, Color=Orange}"/>
<Button ImageSource="{icons:Icon mdi:Account}" Text="Tài khoản"/>
```

Với `Label`, lấy chuỗi và tên font từ `IconGlyph`:

```csharp
var glyph = IconGlyph.Parse("mdi:Home");
label.FontFamily = glyph.GetFontFamily();   // bí danh font đã đăng ký
label.Text = glyph.Text;
```

`ToImageSource(color, size)` trả về `FontImageSource`. Chưa kiểm thử trên thiết bị.

## 6. Dùng phần Core (Blazor, API, code chung)

`Contellation.Icons.Core` không phụ thuộc UI:

```csharp
IconGlyph g = IconGlyph.Parse("fa:Star");
string text = g.Text;              // ký tự cần vẽ
string css  = g.Font.FamilyName;   // tên họ font
int code    = g.CodePoint;         // mã Unicode (có thể > 0xFFFF)
string? name = g.Name;             // "Star"
IconGlyph.TryParse("fa:xyz", out var x);   // false nếu không có

IconCatalog.GetNames(IconSet.MaterialDesign);     // toàn bộ tên (làm trình chọn)
IconCatalog.TryGet(IconSet.FluentRegular, "Home24", out var home);

FontAwesomeIcon.Heart.ToGlyph(FontAwesomeStyle.Regular);   // chọn kiểu nét
FluentRegularIcon.Home24.ToFilled();                       // Regular → Filled cùng tên
```

Blazor chỉ cần cung cấp file font qua `@font-face` rồi hiển thị `glyph.Text` với `font-family: <FamilyName>`.

## 7. Giấy phép

- **Font Awesome Free 6.5.1** (Solid, Regular, Brands): font SIL OFL 1.1, biểu tượng CC BY 4.0 — **cần ghi nhận nguồn** trong ứng dụng.
- **Material Design Icons 7.4.47**: Apache 2.0.
- **Fluent System Icons** (và danh sách tên của WPF-UI): MIT.
- **Font Awesome Pro đã được gỡ khỏi repo**: các file `fa-*-pro.ttf`, `fa-light-300`, `fa-thin-100`, `fa-duotone-900`, `fa-sharp-*` là font trả phí, giấy phép Pro không cho phép đưa file font vào repo công khai. Vì vậy các biểu tượng chỉ có ở Pro (khoảng 2.200 tên trong enum cũ `IconType`) **không còn** trong `FontAwesomeIcon`, và các kiểu Light/Thin/Duotone/Sharp không còn. Nếu dự án có giấy phép Pro, hãy đặt font Pro ở **repo riêng tư**.

Chi tiết, điều kiện ghi nhận nguồn và liên kết: [`ThirdPartyLicenses/ReadMe.md`](ThirdPartyLicenses/ReadMe.md).

## 8. Font và build

- Font được nhúng vào assembly (WPF: `Resource`; MAUI: `EmbeddedResource`) — không cần cài font vào máy. Assembly WPF/MAUI khoảng 7 MB vì chứa cả 6 font (Fluent chiếm ~5 MB).
- Cả 6 font (FA Free ×3, MDI, Fluent ×2) lưu trong repo dạng nén `*.ttf.gz.b64` ở `Libraries/Icons/Fonts/` và **tự giải nén khi build** (cần MSBuild của .NET SDK / Visual Studio, đã có sẵn). Chi tiết trong [`Fonts/ReadMe.md`](Fonts/ReadMe.md).
- Danh sách font và đường dẫn được gom ở [`Contellation.Icons.Fonts.targets`](Contellation.Icons.Fonts.targets), dùng chung cho WPF và MAUI.

## 9. Chuyển từ hai thư viện cũ

Hai thư viện cũ (shared project `Contellation.Custom.Icons` cùng các thư mục `Icon/` trong Enums/Helpers/Extensions/Converters/Interfaces/Structs) chưa có mã nào dùng (trừ vài chỗ gõ thẳng FontFamily Font Awesome trong XAML, xem bên dưới), nên đã **thay hẳn** bằng thư viện này (không để lại bản trùng).

| Cũ | Mới |
|---|---|
| `SymbolRegular`, `SymbolFilled` | `FluentRegularIcon`, `FluentFilledIcon` (cùng tên, cùng mã) |
| `SymbolIcon { Symbol, Filled }` | `<icons:Icon Kind="fluent:Home24"/>` / `Kind="fluent-filled:Home24"` |
| `SymbolExtensions.Swap`, `SymbolGlyph.Parse` | `ToFilled()` / `ToRegular()` / `WithFilled(bool)`, `IconGlyph.Parse` |
| `IconType` (Font Awesome 6 Pro + Free) | `FontAwesomeIcon` (chỉ phần Free; tên cũ còn dùng được nếu có trong Free) |
| `MaterialIcons` | `MaterialDesignIcon` |
| `IconBlock`, `Icons.Icon`, `Materials.IconBlock` | `Icon` |
| `Awesome.Spin / SpinDuration / Rotation / Flip` | `Icon.Spin / SpinDuration / Rotation / Flip` |
| `Awesome.Inline` / `Pattern` | `IconText.Text` (`:fa.Star:`) |
| `IconImage`, `IconSource`, `ToImageSource` | `{icons:Icon}` / `IconRenderer.ToImageSource` |
| `ToGeometry`, `ToText` | `{icons:Icon}` / `IconRenderer.ToGeometry`, `IconGlyph.Text` |
| `IconFont` (Regular/Solid/Brands/Light/Thin), `In_IconFont` | `IconSet` + tiền tố (`fa`, `far`, `fab`) |

**Không chuyển** (cố ý bỏ): `FormsIconHelper` (vẽ ra `System.Drawing.Bitmap` bằng GDI+), `ProFonts` (nạp font Pro), `NativeMethod` + `BitMapInfo` (P/Invoke GDI), và nhóm `IconElement/FontIcon/ImageIcon/IconSource` kiểu WPF-UI — `Icon` + `{icons:Icon}` thay thế toàn bộ. Cần bitmap GDI+ cho WinForms thì nói để bổ sung lại.

## 10. Hạn chế đã biết

- Mới build được trên Linux (không có WPF runtime), **chưa chạy thử giao diện trên Windows**; MAUI chỉ mới build Android, chưa chạy trên thiết bị. Danh sách kiểm thử ở cuối báo cáo của nhánh.
- Một biểu tượng = một màu (font đơn sắc); chưa có Duotone (là bản Pro).
- Chưa có bản `.ttf` thật trong repo, font đều ở dạng `.b64` (xem mục 8). Thư mục `Contellation.Custom/Fonts/` cũ đã xoá; các `FontFamily` Font Awesome/MDI khai báo sẵn trong `Contellation.Custom.Controls/Generic/FontFamily.xaml` nay trỏ tới `Contellation.Icons.Wpf` (khoá `*_Pro` đã bỏ; icon lịch của DatePicker/DateTimePicker/CalendarDatePicker đổi từ glyph Pro `f783` sang `calendar-days` `f073` của bản Free).
