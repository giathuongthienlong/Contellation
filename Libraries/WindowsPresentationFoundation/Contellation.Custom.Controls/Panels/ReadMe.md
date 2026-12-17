# Panels

```xml
xmlns:ui="http://schemas.contellation.com/wpf"   <!-- hoặc clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom -->
xmlns:icons="http://schemas.contellation.com/icons"
```

| Panel | Mô tả | Thuộc tính |
|---|---|---|
| `CirclePanel` | Xếp phần tử con trên một vòng tròn. | `Diameter` (mặc định 170), `OffsetAngle` (độ), `KeepVertical` (giữ chữ đứng thay vì xoay theo vòng) |
| `SimplePanel` | Như `Grid` một ô: mọi con chồng lên nhau, kích thước bằng con lớn nhất. Nhẹ hơn `Grid`. | — |
| `ResponsiveGrid` | Lưới 12 cột theo breakpoint | [../ResponsiveGrids/Readme.md](../ResponsiveGrids/Readme.md) |
| Panel ảo hoá | `VirtualizingWrapPanel`, ... | [../Virtualizings/ReadMe.md](../Virtualizings/ReadMe.md) |

```xml
<ui:CirclePanel Diameter="200" OffsetAngle="-90">
    <TextBlock Text="12" /> <TextBlock Text="3" /> <TextBlock Text="6" /> <TextBlock Text="9" />
</ui:CirclePanel>
```

Panel không có style. Hiệu ứng di chuyển mượt khi thêm/xoá con: xem `ui:PanelElement.FluidMoveBehavior` trong [../Attachs/ReadMe.md](../Attachs/ReadMe.md).
