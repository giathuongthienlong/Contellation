# ThumbRate — đánh giá thích / không thích

```xml
xmlns:ui="http://schemas.contellation.com/wpf"   <!-- hoặc clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom -->
xmlns:icons="http://schemas.contellation.com/icons"
```

```xml
<ui:ThumbRate State="{Binding Rating, Mode=TwoWay}" StateChanged="OnRated" />
```

- **Thuộc tính:** `State`, kiểu `ThumbRateState` (`None`, `Liked`, `Disliked`). Bấm lại nút đang chọn thì trở về `None`.
- **Sự kiện:** `StateChanged`.
- **Style:** `DefaultUiThumbRateStyle`. Màu chọn: `C_SelectionBackgroundBrush`.
