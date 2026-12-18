# ProgressRing — vòng tiến độ

```xml
xmlns:ui="http://schemas.contellation.com/wpf"   <!-- hoặc clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom -->
xmlns:icons="http://schemas.contellation.com/icons"
```

```xml
<ui:ProgressRing Progress="{Binding Percent}" Width="48" Height="48" />
<ui:ProgressRing IsIndeterminate="True" />
```

| Thuộc tính | Ý nghĩa |
|---|---|
| `Progress` | 0–100. Mặc định 50. |
| `IsIndeterminate` | Quay liên tục. |
| `EngAngle`, `IndeterminateAngle` | Góc cung (đọc/ghi nội bộ, ít dùng). |
| `CoverRingStroke` (gắn), `CoverRingVisibility` | Màu và hiện/ẩn vòng nền. |

- **Style:** `DefaultProgressRingStyle` (khoá mới). Màu theo `C_AccentBrush`.
- Chỉ báo tải đa dạng hơn (9 kiểu, % theo số lượng/dung lượng): xem [`Loading`](../Loadings/ReadMe.md).
