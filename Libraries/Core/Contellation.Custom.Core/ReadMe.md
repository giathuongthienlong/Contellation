# Contellation.Custom.Core

Lõi dùng chung, **không phụ thuộc UI**, cho thư viện control WPF (`Contellation.Custom`) và MAUI (`Contellation.Custom.Maui`).
Tài liệu tổng (kiến trúc, cách merge, bảng khoá chủ đề) nằm ở
[`Libraries/WindowsPresentationFoundation/Contellation.Custom.Controls/ReadMe.md`](../../WindowsPresentationFoundation/Contellation.Custom.Controls/ReadMe.md).

- **TFM:** `netstandard2.0`.
  - WPF `net6.0-windows` và MAUI `net10.0-*` đều tham chiếu được.
  - Không phát sinh cảnh báo net6.0 hết hỗ trợ, và có thể dùng lại ở dự án khác.
- **Không** tham chiếu WPF, MAUI hay package ngoài.

## Nội dung

| Thư mục | Kiểu | Namespace | Ghi chú |
|---|---|---|---|
| `Enums/` | `ApplicationTheme`, `ControlAppearance`, `NumberBoxSpinButtonPlacementMode`, `NumberBoxValidationMode` | `Contellation.Custom.Enums.Control` | Chuyển từ WPF, giữ namespace cũ |
| `Interfaces/` | `INumberFormatter`, `INumberParser` | `Contellation.Custom.Interfaces.Control.Number` | Chuyển từ WPF, giữ tên/namespace cũ |
| `Numbers/` | `ValidateNumberFormatter` | `Contellation.Custom.Controls.Boxs.Number` | Chuyển từ WPF, giữ namespace cũ |
| `Numbers/` | `NumberValueHelper` | `Contellation.Custom.Core.Numbers` | Mới |
| `Themes/` | `ThemeKeys`, `ThemePalette` | `Contellation.Custom.Core.Themes` | Mới |

- Các kiểu được chuyển sang Core có `TypeForwardedTo` trong assembly `Contellation.Custom` (WPF).
- Interface mới về sau dùng tiền tố `In_`. Hai interface cũ giữ tên để không phá code.

## NumberValueHelper

| Hàm | Mô tả |
|---|---|
| `Clamp(_value, _minimum, _maximum)` | Giới hạn trong khoảng; nếu min > max thì max được ưu tiên; NaN giữ nguyên |
| `Round(_value, _decimalPlaces)` | Làm tròn `AwayFromZero`, số chữ số giới hạn 0..15 |
| `Coerce(_value, _min, _max, _decimalPlaces)` | Làm tròn rồi giới hạn; `null` giữ `null` |
| `Step(_value, _change, _min, _max)` | (`_value` ?? 0) + `_change`, rồi giới hạn |
| `Format(_value, _decimalPlaces, _provider)` | Mẫu `N{d}` theo văn hoá (mặc định CurrentCulture); `null` → `""` |
| `TryParse(_text, out _value, _provider)` | `NumberStyles.Any`; chuỗi rỗng, NaN hoặc vô cực → `false` |

- NumberBox WPF dùng `Clamp` và `Step`.
- NumberBox MAUI dùng toàn bộ các hàm.

## ThemeKeys / ThemePalette

- `ThemeKeys`: hằng số tên khoá chủ đề (`AccentBrush`, `ControlForeground`, ...). Có thêm `ThemeKeys.Colors` (tên khoá kiểu Color) và `AllColorKeys`.
- `ThemePalette.Light`, `ThemePalette.Dark`, `ThemePalette.HighContrast` và `ThemePalette.Get(ApplicationTheme)`: giá trị `#AARRGGBB`.
  - HighContrast: nền đen, chữ trắng, nhấn vàng (`ApplicationTheme.HighContrast` không còn bị coi là Dark).
  - Mỗi bộ có 41 khoá: 29 khoá gốc + 12 khoá bổ sung cho Calendar/DatePicker/MessageBox/DataGrid/ô nhập (`ControlHighlightBackground`, `ControlSelectionBrush`, `DataGridBorderBrush`, `DataGridRow*`, ...).
  - MAUI dựng ResourceDictionary trực tiếp từ đây.
  - WPF có bản XAML tĩnh cùng giá trị. Khi đổi màu phải sửa cả `Themes/Theme.Light.xaml`, `Themes/Theme.Dark.xaml` và `Themes/Theme.HighContrast.xaml`.

## Build

```bash
dotnet build Libraries/Core/Contellation.Custom.Core/Contellation.Custom.Core.csproj
```
