# ToggleSwitch — công tắc bật/tắt

`ui:ToggleSwitch` kế thừa `ToggleButton` (`IsChecked`, `Command`, `Checked`/`Unchecked`...).

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `OnContent` | `object?` | `null` | Nhãn khi bật. |
| `OffContent` | `object?` | `null` | Nhãn khi tắt. |
| `LabelPosition` | `HorizontalPlacement` | `Right` | Nhãn nằm bên trái/phải công tắc. |

```xml
<ui:ToggleSwitch IsChecked="{Binding IsDarkMode}" OnContent="Tối" OffContent="Sáng" />
<ui:ToggleSwitch Content="Thông báo" LabelPosition="Left" />
```

Thay đổi: style tự áp qua `DefaultStyleKey`; bỏ `OverridesDefaultStyle` khỏi style mặc định; sửa đường dẫn merge `Generics/Styles.xaml` → `Generic/Style.xaml`; màu chữ theo `ControlForeground`. Khoá style: `DefaultUiToggleSwitchStyle`.
