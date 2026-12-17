# Themes — chủ đề Light / Dark / HighContrast

```csharp
using Contellation.Custom.Themes;
using Contellation.Custom.Enums.Control; // ApplicationTheme

ThemeManager.Apply(ApplicationTheme.Dark);   // Light | Dark | HighContrast
ThemeManager.Toggle();                       // Light <-> Dark
ThemeManager.ThemeChanged += (_, theme) => Debug.WriteLine(theme);
```

- `ThemeManager.CurrentTheme` cho biết chủ đề hiện tại.
- `Theme.Light.xaml` được merge sẵn. `ThemeManager` merge `Theme.Dark.xaml` hoặc `Theme.HighContrast.xaml` **sau cùng**, nên các khoá trong đó ghi đè qua `DynamicResource`.
- **Khoá chủ đề** (bảng đầy đủ ở mục 4 của [../ReadMe.md](../ReadMe.md)):
  - `ControlForeground(Secondary)`, `ControlBackground(PointerOver/Pressed)`, `ControlBorderBrush(Strong)`;
  - `AccentBrush(Light/Dark)`, `AccentForeground`;
  - `PopupBackground`, `PopupBorderBrush`;
  - `Info/Success/Caution/DangerBrush`;
  - `ControlSelectionBrush`, `ControlFocusIndicatorBrush`, `ControlSubtleBackground`, `ControlDisabled*`.
- **Bảng màu cũ `Col_*` / `C_*`** (`Generic/Color.xaml`) chỉ có giá trị Light. Dark và HighContrast ghi đè những khoá còn được control dùng (đen trong suốt → trắng trong suốt, nền trắng → nền tối). Code mới **không** dùng `Col_*`: xem `CODING_CONVENTIONS.md`.

Thêm màu tuỳ biến cho ứng dụng: khai báo cùng khoá trong `App.xaml` **sau** dictionary của thư viện, và luôn tham chiếu bằng `DynamicResource`.
