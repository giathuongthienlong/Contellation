# RadioButton

`ui:RadioButton` kế thừa `System.Windows.Controls.RadioButton` và tự nhận style của thư viện (giao diện của commit gốc). `ui:ClockRadioButton` (dùng trong đồng hồ chọn giờ) nay kế thừa `ui:RadioButton`.

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"

<StackPanel>
    <ui:RadioButton Content="Nam" GroupName="Gender" IsChecked="{Binding IsMale}" />
    <ui:RadioButton Content="Nữ" GroupName="Gender" />
</StackPanel>
```

| Khoá style | Dùng cho |
|---|---|
| `DefaultRadioButtonStyle` | RadioButton gốc của WPF: `Style="{StaticResource DefaultRadioButtonStyle}"` |
| `DefaultUiRadioButtonStyle` | Style mặc định của `ui:RadioButton` (để `BasedOn`) |

**Thay đổi API:** RadioButton gốc của WPF không còn tự nhận style thư viện (style ngầm định cho control gốc đã bỏ theo quy ước chung). Đổi `<RadioButton>` thành `<ui:RadioButton>` hoặc gán style có khoá ở trên. Sửa đường dẫn merge `Generics/Styles.xaml` → `Generic/Style.xaml`.
