# Flyout — nội dung nổi gắn với control

`ui:Flyout` là `ContentControl` hiển thị nội dung của nó trong một Popup cạnh phần tử cha.

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

| Thành viên | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `IsOpen` | `bool` | `false` | Đang mở. |
| `Placement` | `PlacementMode` | `Top` | Vị trí so với phần tử cha. |
| `Opened`, `Closed` | sự kiện định tuyến | | Khi mở / đóng. |
| `Show()`, `Hide()` | phương thức | | Mở / đóng bằng code. |

```xml
<Grid>
    <ui:Button Content="Thông tin" Click="OnInfoClick" />
    <ui:Flyout x:Name="InfoFlyout" Placement="Bottom">
        <TextBlock Margin="12" Text="Phiên bản 1.0" />
    </ui:Flyout>
</Grid>
```

```csharp
private void OnInfoClick(object sender, RoutedEventArgs e) => InfoFlyout.Show();
```

Thay đổi: style tự áp qua `DefaultStyleKey`; bỏ `OverridesDefaultStyle` trong style mặc định (gây lỗi khởi tạo); màu nền/viền/chữ theo khoá chủ đề `C_PopupBackgroundBrush`, `Col_StrokeDefaultBrush`, `C_TextPrimaryBrush`; `ContentTemplate` được truyền vào nội dung.
