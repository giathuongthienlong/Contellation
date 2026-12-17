# Arc — cung tròn

`ui:Arc` là một `Shape` vẽ cung tròn từ `StartAngle` đến `EndAngle` (độ; 0° = hướng 3 giờ, góc tăng ngược chiều kim đồng hồ). Dùng trong `ProgressRing` và `Loading`.

```xml
xmlns:ui="http://schemas.contellation.com/wpf"   <!-- hoặc clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom -->
xmlns:icons="http://schemas.contellation.com/icons"
```

```xml
<ui:Arc Width="48" Height="48" StartAngle="-180" EndAngle="90"
        Stroke="{DynamicResource C_AccentBrush}" StrokeThickness="4" StrokeStartLineCap="Round" StrokeEndLineCap="Round" />
```

- **Thuộc tính:** `StartAngle`, `EndAngle`, cùng toàn bộ thuộc tính của `Shape` (`Stroke`, `StrokeThickness`, ...).
- Không có style hay template riêng, vì đây là `Shape`.
