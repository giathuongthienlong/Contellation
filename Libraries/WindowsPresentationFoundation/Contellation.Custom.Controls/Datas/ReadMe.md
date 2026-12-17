# Datas — danh sách, bảng, cây

```xml
xmlns:ui="http://schemas.contellation.com/wpf"   <!-- hoặc clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom -->
xmlns:icons="http://schemas.contellation.com/icons"
```

| Control | Hướng dẫn |
|---|---|
| `DataGrid` (+ các cột, lọc, phân trang, LoadMore, nhóm) | [DataGrids/ReadMe.md](DataGrids/ReadMe.md) |
| `ListView`, `ListViewItem`, `GridViewColumn` | mục 1 |
| `TreeViewItem` và style `TreeView` gốc | mục 2 |
| `TreeGrid` (cây + cột) | mục 3 |

## 1. ListView

```xml
<ui:ListView ItemsSource="{Binding Orders}" ViewState="GridView">
    <ui:ListView.View>
        <GridView>
            <ui:GridViewColumn Header="Mã" DisplayMemberBinding="{Binding Code}" MinWidth="80" />
            <ui:GridViewColumn Header="Khách hàng" DisplayMemberBinding="{Binding Customer}" MaxWidth="300" />
        </GridView>
    </ui:ListView.View>
</ui:ListView>
```

- `ListView.ViewState`: `Default` hoặc `GridView`. Template đổi theo giá trị này. Khi dùng `GridView` thì đặt `ViewState="GridView"`.
- `GridViewColumn` có thêm `MinWidth` / `MaxWidth`.
- **Style:**
  - `DefaultUiListViewStyle`, `DefaultUiListViewItemStyle` (khoá mới);
  - khoá cũ `ListViewStyle`, `ListViewItemStyle` vẫn dùng được.

## 2. TreeView

- `ui:TreeViewItem` có thêm `Icon` (chuỗi Kind). Style: `DefaultUiTreeViewItemStyle`.
- `TreeView` / `TreeViewItem` gốc: dùng `DefaultTreeViewStyle` / `DefaultTreeViewItemStyle`.

## 3. TreeGrid — cây có cột

```xml
<ui:TreeGrid ItemsSource="{Binding Departments}" ChildrenPath="Children" Indent="16">
    <ui:GridViewColumn Header="Tên" DisplayMemberBinding="{Binding Name}" Width="240" />
    <ui:GridViewColumn Header="Số NV" DisplayMemberBinding="{Binding EmployeeCount}" Width="80" />
</ui:TreeGrid>
```

- `TreeGrid` kế thừa `TreeView`: chọn, bàn phím và `IsExpanded` có sẵn.
- **Cột:** khai báo trực tiếp (thuộc tính `Columns`, kiểu `GridViewColumnCollection`).
  - Cột đầu dùng `DisplayMemberBinding` sẽ tự có nút mở rộng và thụt lề theo cấp.
  - Muốn tự làm cột đầu thì dùng `CellTemplate` có `ui:TreeGridExpander`.
- **`ChildrenPath`:** tên thuộc tính chứa con. Control tự tạo `HierarchicalDataTemplate`. Cũng có thể tự gán `ItemTemplate` dạng `HierarchicalDataTemplate`.
- **`Indent`:** độ thụt lề mỗi cấp, mặc định 16. `TreeGridItem.Level` (chỉ đọc) cho biết cấp.
- **Style:** `DefaultTreeGridStyle`, `DefaultTreeGridItemStyle`, `DefaultTreeGridExpanderStyle`.
- **Thay đổi:**
  - Trước đây mọi phương thức ném `NotImplementedException` và XAML trống. Nay đã cài đặt đầy đủ.
  - `Headers` (`TreeGridHeader`) thành `[Obsolete]`: vẫn dùng được và được chuyển thành cột.
