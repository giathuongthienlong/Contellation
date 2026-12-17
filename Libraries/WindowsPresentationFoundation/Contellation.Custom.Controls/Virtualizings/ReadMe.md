# Virtualizings — danh sách ảo hoá (nhiều phần tử)

```xml
xmlns:ui="http://schemas.contellation.com/wpf"   <!-- hoặc clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom -->
xmlns:icons="http://schemas.contellation.com/icons"
```

| Control | Mô tả | Thuộc tính |
|---|---|---|
| `VirtualizingWrapPanel` | Panel xếp tràn dòng có ảo hoá | `Orientation`, `ItemSize`, `SpacingMode` (`None`, `Uniform`, `BetweenItemsOnly`, `StartAndEndOnly`), `StretchItems`, `ScrollLineDelta`, `MouseWheelDelta` |
| `VirtualizingGridView` | `ListView` dựng sẵn với `VirtualizingWrapPanel` (lưới thẻ) | `Orientation`, `SpacingMode`, `StretchItems` |
| `VirtualizingItemsControl` | `ItemsControl` bật ảo hoá + cuộn | `CacheLengthUnit` |

```xml
<ui:VirtualizingGridView ItemsSource="{Binding Photos}" SpacingMode="Uniform" StretchItems="True">
    <ui:VirtualizingGridView.ItemTemplate>
        <DataTemplate><Image Width="160" Height="120" Source="{Binding Thumb}" /></DataTemplate>
    </ui:VirtualizingGridView.ItemTemplate>
</ui:VirtualizingGridView>
```

- **Style:** `DefaultVirtualizingGridViewStyle`, `DefaultVirtualizingItemsControlStyle`, `DefaultVirtualizingWrapPanelStyle` (khoá mới).
- **Thay đổi:** xoá lớp rỗng `VirtualizingUniformGrid` (internal, `[Obsolete]`, không nơi nào dùng).
