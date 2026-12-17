# Buttons — nút bấm

```xml
xmlns:ui="http://schemas.contellation.com/wpf"   <!-- hoặc clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom -->
xmlns:icons="http://schemas.contellation.com/icons"
```

| Control | Hướng dẫn |
|---|---|
| `Button` | [Normal/ReadMe.md](Normal/ReadMe.md) |
| `DropDownButton` | [DropDown/ReadMe.md](DropDown/ReadMe.md) |
| `RadioButton`, `ClockRadioButton` | [Radio/ReadMe.md](Radio/ReadMe.md) |
| `HyperlinkButton`, `AnchorButton` | mục 1 |
| `SplitButton` | mục 2 |
| `ToggleButton` gốc | mục 3 |

## 1. HyperlinkButton / AnchorButton — mở liên kết

```xml
<ui:HyperlinkButton Content="Tài liệu" NavigateUri="https://example.com/docs" />
<ui:AnchorButton Content="Trang chủ" NavigateUri="https://example.com" />
```

- `NavigateUri`: bấm vào thì mở bằng trình duyệt mặc định.
- `AnchorButton` là `HyperlinkButton` với kiểu chữ dạng liên kết.
- **Style:**
  - `DefaultUiHyperlinkButtonStyle`.
  - `AnchorButton`: dùng khoá `DefaultAnchorButtonStyle` (mới). Khoá cũ `DefaultUiAnchorStyle` vẫn dùng được.

## 2. SplitButton — nút chính + mũi tên mở menu

```xml
<ui:SplitButton Content="Lưu" Click="OnSave">
    <ui:SplitButton.Flyout>
        <ContextMenu>
            <MenuItem Header="Lưu thành..." Click="OnSaveAs" />
        </ContextMenu>
    </ui:SplitButton.Flyout>
</ui:SplitButton>
```

- **Thuộc tính:** `Flyout` (kiểu `object`; `ContextMenu` mở ngay dưới nút), `IsDropDownOpen`.
- **Style:** `DefaultUiSplitButtonStyle`.

## 3. ToggleButton gốc

Gán `Style="{StaticResource DefaultToggleButtonStyle}"`. Khi bật dùng màu nhấn `C_AccentBrush` / `C_AccentHoverBrush` / `C_AccentPressedBrush` với chữ `C_TextOnAccentBrush`, viền focus `C_FocusIndicatorBrush` (bảng màu: [Themes/ReadMe.md](../Themes/ReadMe.md)).
