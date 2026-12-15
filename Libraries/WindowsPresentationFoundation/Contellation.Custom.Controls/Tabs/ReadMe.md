# TabControl — thẻ kéo-thả (`ui:TabControl`, `ui:TabItem`)

`ui:TabControl` kế thừa `System.Windows.Controls.TabControl`, dùng như TabControl bình thường và có thêm kéo-thả
(gộp ý tưởng kéo-thả kiểu Dragablz vào một control gọn, không cần thư viện ngoài):

- Kéo thẻ để **đổi thứ tự** trong cùng control.
- Kéo thẻ sang **một `ui:TabControl` khác** có cùng `DragGroup` (kể cả ở cửa sổ khác).
- Kéo thẻ ra ngoài để **tách thành cửa sổ mới** (`AllowTearOut`).
- Nút **Đóng** trên từng thẻ, nút **+** thêm thẻ.
- `Esc` khi đang kéo: huỷ, thẻ về chỗ cũ.

`TabView` / `TabViewItem` nay kế thừa `ui:TabControl` / `ui:TabItem` nên cũng có đủ các tính năng trên.

## Khai báo

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

Style nằm ở `Tabs/TabControls/TabControl.xaml` (đã merge trong `Generic/Contellation.xaml`).

## Thuộc tính `ui:TabControl`

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `AllowDragReorder` | `bool` | `true` | Cho phép kéo để đổi thứ tự / chuyển thẻ. |
| `DragGroup` | `string?` | `null` | Các TabControl cùng giá trị nhận thẻ của nhau. `null` = chỉ đổi thứ tự trong chính nó. |
| `AllowTearOut` | `bool` | `false` | Kéo thẻ ra ngoài dải tiêu đề + ra khỏi cửa sổ → mở cửa sổ mới chứa thẻ. |
| `ShowCloseButton` | `bool` | `false` | Hiện nút đóng trên thẻ (thẻ nào `IsClosable=False` thì không có). |
| `ShowAddButton` | `bool` | `false` | Hiện nút `+` cuối dải thẻ. |
| `NewItemFactory` | `Func<object>?` | `null` | Tạo phần tử cho thẻ mới. `null` + không dùng ItemsSource → thêm `ui:TabItem` trống. |
| `TearOutWindowFactory` | `Func<TabControl, Window>?` | `null` | Tạo cửa sổ khi tách thẻ (nhận TabControl mới). `null` → `ui:Window` mặc định. |
| `CloseWindowWhenEmpty` | `bool` | `false` | Đóng cửa sổ chứa control khi hết thẻ (hữu ích cho cửa sổ tách ra). |
| `HeaderBackground` | `Brush?` | `ControlSubtleBackground` | Nền dải tiêu đề. |

## Thuộc tính `ui:TabItem`

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `IsClosable` | `bool` | `true` | Thẻ có nút đóng (khi `ShowCloseButton=True`). |
| `IsDraggable` | `bool` | `true` | Thẻ có thể kéo. |
| `IsDragging` | `bool` (chỉ đọc) | `false` | Đang được kéo (dùng trong trigger style). |

Với `ItemsSource`, gắn qua `ItemContainerStyle` (TargetType `ui:TabItem`), ví dụ `IsClosable="{Binding CanClose}"`.

## Lệnh và sự kiện

| Tên | Loại | Ghi chú |
|---|---|---|
| `TabControl.CloseTabCommand` | `RoutedCommand` | Tham số: TabItem hoặc phần tử dữ liệu. Nút đóng trong template dùng lệnh này. |
| `TabControl.AddTabCommand` | `RoutedCommand` | Nút `+` dùng lệnh này. |
| `TabClosing` | `TabClosingEventArgs` | Trước khi đóng; `Cancel = true` để giữ thẻ. |
| `TabClosed` | `TabClosingEventArgs` | Sau khi đã gỡ thẻ. |
| `NewTabRequested` | `NewTabRequestedEventArgs` | Trước khi thêm thẻ; gán `NewItem` để tự cung cấp phần tử (với ItemsSource bắt buộc phải gán, hoặc dùng `NewItemFactory`). |
| `TabMoved` | `TabMovedEventArgs` | Sau khi đổi chỗ / chuyển control (`SourceTabControl`, `OldIndex`, `TargetTabControl`, `NewIndex`). |
| `TabTearingOut` | `TabTearOutEventArgs` | Trước khi tách cửa sổ; `Cancel = true` để chặn. |
| `TabTornOut` | `TabTearOutEventArgs` | Sau khi tách (`Window`, `NewTabControl`). |

## Ví dụ

```xml
<!-- Thẻ khai báo trực tiếp: kéo đổi thứ tự, đóng, thêm -->
<ui:TabControl ShowCloseButton="True" ShowAddButton="True">
    <ui:TabItem Header="Trang chủ" IsClosable="False">
        <TextBlock Margin="12" Text="Nội dung 1" />
    </ui:TabItem>
    <ui:TabItem Header="Báo cáo">
        <TextBlock Margin="12" Text="Nội dung 2" />
    </ui:TabItem>
</ui:TabControl>
```

```xml
<!-- Hai control cùng nhóm: kéo thẻ qua lại, kéo ra ngoài để tách cửa sổ -->
<Grid>
    <Grid.ColumnDefinitions>
        <ColumnDefinition />
        <ColumnDefinition />
    </Grid.ColumnDefinitions>
    <ui:TabControl Grid.Column="0" DragGroup="Docs" AllowTearOut="True" ShowCloseButton="True"
                   ItemsSource="{Binding LeftDocs}" DisplayMemberPath="Title" />
    <ui:TabControl Grid.Column="1" DragGroup="Docs" AllowTearOut="True" ShowCloseButton="True"
                   ItemsSource="{Binding RightDocs}" DisplayMemberPath="Title" />
</Grid>
```

- Với `ItemsSource`, nguồn phải là `IList` thay đổi được (khuyên dùng `ObservableCollection<T>`); đổi thứ tự dùng `ObservableCollection.Move` nếu có.
- Khi kéo sang control khác, phần tử dữ liệu được gỡ khỏi nguồn này và thêm vào nguồn kia → kiểu phần tử phải hợp với cả hai nguồn.
- Cửa sổ tách ra: một `ui:TabControl` mới chép cấu hình (`DragGroup`, `ShowCloseButton`, `ItemTemplate`, `ContentTemplate`, ...) và `CloseWindowWhenEmpty = True`; nguồn mới cùng kiểu với nguồn cũ nếu tạo được.

## Style cho TabControl gốc

Thư viện không còn tự áp style lên `TabControl`/`TabItem` gốc của WPF. Muốn dùng giao diện cũ:

```xml
<TabControl Style="{DynamicResource DefaultTabControlStyle}"
            ItemContainerStyle="{DynamicResource DefaultTabItemStyle}" />
```

## Dragablz đã gỡ

Mã Dragablz nhúng (`TabablzControl`, `Layout`, `DragablzItem`, `IInterTabClient`, các enum/event/handler/converter `Dragablz`/`Dockablz`,
theme MahApps/MaterialDesign) **đã bị xoá**. Chuyển sang `ui:TabControl`:

| Dragablz | `ui:TabControl` |
|---|---|
| `<dragablz:TabablzControl>` | `<ui:TabControl>` |
| `InterTabController` + `IInterTabClient` (tách cửa sổ) | `AllowTearOut="True"` (+ `DragGroup` để kéo qua lại giữa các control) |
| `ShowDefaultCloseButton` | `ShowCloseButton` (nút Đóng trên từng thẻ, lệnh `CloseTabCommand`, sự kiện `TabClosing`) |
| `ShowDefaultAddButton` / `NewItemFactory` | `ShowAddButton` + `NewItemFactory` hoặc sự kiện `NewTabRequested` |

## Chủ đề

Dải tiêu đề `ControlSubtleBackground`, thẻ chọn `ControlBackground` + gạch `AccentBrush`, hover `ControlBackgroundPointerOver`,
chữ `ControlForeground` / `ControlForegroundSecondary`. Biểu tượng: `fa:Xmark` (đóng), `fa:Plus` (thêm).
