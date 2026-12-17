# Texts — TextBlock, Label, AccessText

```xml
xmlns:ui="http://schemas.contellation.com/wpf"   <!-- hoặc clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom -->
xmlns:icons="http://schemas.contellation.com/icons"
```

## `ui:TextBlock` — bậc chữ

```xml
<ui:TextBlock FontTypography="Title" Text="Báo cáo tháng" />
<ui:TextBlock FontTypography="Caption" Text="Cập nhật 5 phút trước" Foreground="{DynamicResource ControlForegroundSecondary}" />
```

| `FontTypography` | Cỡ | Đậm |
|---|---|---|
| `Caption` | 12 | thường |
| `Body` (mặc định) | 14 | thường |
| `BodyStrong` | 14 | SemiBold |
| `Subtitle` | 20 | SemiBold |
| `Title` | 28 | SemiBold |
| `TitleLarge` | 40 | SemiBold |
| `Display` | 68 | SemiBold |

- Đặt `FontSize`/`FontWeight` trực tiếp thì giá trị đó thắng.
- **Style:** `DefaultUiTextBlockStyle`.
- **Thay đổi:** trước đây `FontTypography` không có tác dụng gì.

## Control gốc

`TextBlock`, `Label`, `AccessText` gốc **không** bị đổi giao diện. Muốn dùng giao diện thư viện thì gán `DefaultTextBlockStyle`, `DefaultLabelStyle` hoặc `DefaultAccessTextStyle`.
