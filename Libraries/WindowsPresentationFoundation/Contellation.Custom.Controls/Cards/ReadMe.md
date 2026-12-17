# Cards — thẻ nội dung

```xml
xmlns:ui="http://schemas.contellation.com/wpf"   <!-- hoặc clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom -->
xmlns:icons="http://schemas.contellation.com/icons"
```

| Control | Lớp cha | Dùng khi |
|---|---|---|
| `Card` | `ContentControl` | Khung nội dung có nền, viền, bo góc, có thể có `Footer`. |
| `CardControl` | `ButtonBase` | Một dòng bấm được (cài đặt, điều hướng): icon + `Header` + nội dung bên phải. |
| `CardExpander` | `Expander` | Thẻ mở rộng/thu gọn. |
| `CardColor` | `Control` | Ô mẫu màu kèm tiêu đề (bảng màu, chú thích). |

```xml
<ui:Card Padding="16">
    <TextBlock Text="Doanh thu hôm nay: 12.500.000 ₫" />
    <ui:Card.Footer>
        <ui:Button Content="Xem chi tiết" />
    </ui:Card.Footer>
</ui:Card>

<ui:CardControl Header="Thông báo" Icon="fa:Bell" Command="{Binding OpenNotificationSettings}">
    <ui:ToggleSwitch IsChecked="{Binding NotificationsEnabled}" />
</ui:CardControl>

<ui:CardExpander Header="Nâng cao" Icon="fa:Sliders" ContentPadding="16">
    <StackPanel> ... </StackPanel>
</ui:CardExpander>

<ui:CardColor Title="Accent" Subtitle="#0078D4" Brush="{DynamicResource C_AccentBrush}" />
```

| Control | Thuộc tính chính |
|---|---|
| `Card` | `Footer`, `HasFooter` (chỉ đọc) |
| `CardControl` | `Header`, `Icon`, `IsVisibleIcon`, `CornerRadius`, `Command` |
| `CardExpander` | `Header`, `Icon`, `IsExpanded`, `CornerRadius`, `ContentPadding` |
| `CardColor` | `Title`, `Subtitle`, `SubtitleFontSize`, `Color` hoặc `Brush`, `CardBrush` |

- **Style:**
  - `DefaultCardStyle`, `DefaultCardColorStyle` (khoá mới, style ngầm định giữ nguyên);
  - `DefaultUiCardControlStyle`;
  - `DefaultUiCardExpanderStyle`.
- Màu nền và viền theo chủ đề (`C_SurfaceBackgroundBrush`, `C_BorderBrush`).
