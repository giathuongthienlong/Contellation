# ClientArea

`ui:ClientArea` là một `Border` dùng trong template của `ui:Window`: vùng nội dung bên dưới TitleBar. Nó tự bù khoảng viền khi cửa sổ phóng to.

```xml
xmlns:ui="http://schemas.contellation.com/wpf"   <!-- hoặc clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom -->
xmlns:icons="http://schemas.contellation.com/icons"
```

- Thường không cần dùng trực tiếp.
- Khi tự viết template cho `ui:Window`, đặt `ContentPresenter` trong `ui:ClientArea`.
- Không có style riêng.
