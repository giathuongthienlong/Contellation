# ComboBox, CheckComboBox, GridComboBox — hộp chọn

Ba control dùng chung một lớp nền `ui:ComboBox`, nên **tìm kiếm**, **LoadMore** và **nút xoá** có ở cả ba:

| Control | Lớp cha | Dùng khi |
|---|---|---|
| `ui:ComboBox` | `System.Windows.Controls.ComboBox` | Chọn một mục |
| `ui:CheckComboBox` | `ui:ComboBox` | Chọn nhiều mục (mỗi dòng có ô check, có "Chọn tất cả") |
| `ui:GridComboBox` | `ui:ComboBox` | Chọn một dòng trong danh sách xổ xuống dạng bảng (DataGrid, nhiều cột) |

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

Style nằm ở `Boxes/Combo/ComboBox.xaml` và đã được merge trong `Generic/Contellation.xaml`.

> **Thay đổi so với commit gốc:** `ComboBox` gốc của WPF **không còn** tự nhận style của thư viện (đúng quy ước ở mục 2.4 của [ReadMe tổng](../../ReadMe.md)). Muốn ComboBox gốc có giao diện thư viện thì dùng `Style="{StaticResource DefaultComboBoxStyle}"` (và `DefaultComboBoxItemStyle` cho item), hoặc chuyển sang `ui:ComboBox`.

## 1. Thuộc tính chung (`ui:ComboBox` và hai lớp con)

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `ClearButtonEnabled` | `bool` | `false` | Hiện nút ✕ xoá lựa chọn khi đã chọn. |
| `HasSelection` | `bool` (chỉ đọc) | `false` | Đang có mục được chọn. |
| `IsSearchEnabled` | `bool` | `false` | Hiện ô tìm kiếm ở đầu danh sách xổ xuống. |
| `SearchText` | `string` | `""` | Chuỗi đang tìm (hai chiều — bind để lọc phía server). |
| `SearchMemberPath` | `string?` | `null` | Thuộc tính dùng để so khớp (đường dẫn có dấu chấm được). Rỗng thì dùng `DisplayMemberPath`, rồi `ToString()`. |
| `IsClientFilterEnabled` | `bool` | `true` | Tự lọc danh sách theo `SearchText` (không phân biệt hoa thường **và dấu tiếng Việt**: "nguyen" khớp "Nguyễn"). Đặt `false` khi lọc ở server. |
| `SearchPlaceholder` | `object` | `"Tìm kiếm..."` | Chữ mờ trong ô tìm kiếm. |
| `ClearSearchOnClose` | `bool` | `true` | Đóng danh sách thì xoá chuỗi tìm. |
| `EmptyContent` | `object` | `"Không có dữ liệu"` | Hiện khi danh sách (sau lọc) rỗng. |
| `IsLoadMoreEnabled` | `bool` | `false` | Bật tải thêm khi cuộn gần cuối danh sách. |
| `HasMoreItems` | `bool` | `true` | Còn dữ liệu để tải. Đặt `false` khi đã hết. |
| `IsLoadingMore` | `bool` | `false` | Hai chiều. Control đặt `true` khi yêu cầu tải; **ứng dụng phải đặt lại `false`** khi tải xong. |
| `LoadMoreThreshold` | `double` | `48` | Khoảng cách tới đáy (px) thì yêu cầu tải. |
| `LoadMoreCommand` | `ICommand?` | `null` | Lệnh tải thêm. |
| `LoadMoreCommandParameter` | `object?` | `null` | Tham số lệnh; để trống thì truyền `SearchText`. |
| `LoadingContent` | `object` | `"Đang tải..."` | Nội dung dòng "đang tải" (kèm biểu tượng xoay). |
| `ui:Element.Icon` | `object?` | `null` | Biểu tượng bên trái, ví dụ `fa:User`. |
| `ui:Element.Placeholder` + `ui:Element.PlaceholderEnabled="True"` | | | Chữ mờ khi chưa chọn. |

Sự kiện / phương thức:

- Sự kiện định tuyến `LoadMore` (cùng lúc với `LoadMoreCommand`).
- `RequestLoadMore()` — yêu cầu tải thêm ngay (bỏ qua nếu đang tải / hết dữ liệu / chưa bật).
- `ClearSelection()` — bỏ chọn (CheckComboBox: bỏ hết các mục đã check).

Lưu ý:

- Lọc phía client dùng `Items.Filter`. Nếu nhiều control dùng chung **cùng một** collection (cùng default view), bộ lọc sẽ ảnh hưởng nhau; khi đó hãy bind mỗi control vào một `CollectionViewSource` riêng.
- Mục đang chọn luôn được giữ lại trong danh sách khi lọc.
- Mở danh sách thì ô tìm kiếm tự nhận focus.

### Ví dụ — ComboBox có tìm kiếm và nút xoá

```xml
<ui:ComboBox Width="260"
             ItemsSource="{Binding Customers}"
             DisplayMemberPath="FullName"
             SelectedItem="{Binding SelectedCustomer}"
             IsSearchEnabled="True"
             ClearButtonEnabled="True"
             ui:Element.Icon="fa:User"
             ui:Element.PlaceholderEnabled="True"
             ui:Element.Placeholder="Chọn khách hàng" />
```

### Ví dụ — LoadMore + tìm ở server

```xml
<ui:ComboBox ItemsSource="{Binding Products}"
             DisplayMemberPath="Name"
             IsSearchEnabled="True"
             IsClientFilterEnabled="False"
             SearchText="{Binding Keyword, UpdateSourceTrigger=PropertyChanged, Delay=300}"
             IsLoadMoreEnabled="True"
             HasMoreItems="{Binding HasMore}"
             IsLoadingMore="{Binding IsLoading}"
             LoadMoreCommand="{Binding LoadMoreProductsCommand}" />
```

```csharp
// ViewModel
public async Task LoadMoreProductsAsync(string? keyword)   // tham số = SearchText
{
    IsLoading = true;                       // control đã tự đặt; gán lại cho rõ
    var page = await _api.GetProductsAsync(keyword, skip: Products.Count, take: 50);
    foreach (var p in page) Products.Add(p);
    HasMore = page.Count == 50;
    IsLoading = false;                      // BẮT BUỘC: nếu không, control sẽ không yêu cầu tải nữa
}

// Khi Keyword đổi: xoá Products, đặt HasMore = true rồi gọi LoadMoreProductsAsync(Keyword).
```

## 2. CheckComboBox — chọn nhiều

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `SelectedItems` | `IList` | collection rỗng | **Hai chiều.** Danh sách mục đã chọn. Control thêm/xoá **trực tiếp** trong list được bind (nên bind một `ObservableCollection<T>`), và theo dõi `INotifyCollectionChanged` nếu ViewModel tự sửa list. |
| `DisplayMode` | `CheckComboBoxDisplayMode` | `Text` | `Text`: "A, B, C"; `Chips`: thẻ có nút ✕; `Count`: "3 mục đã chọn". |
| `Separator` | `string` | `", "` | Dấu ngăn khi `DisplayMode=Text`. |
| `CountFormat` | `string` | `"{0} mục đã chọn"` | Định dạng khi `DisplayMode=Count`. |
| `SelectionText` | `string` (chỉ đọc) | | Chuỗi đang hiển thị. |
| `SelectedCount` | `int` (chỉ đọc) | `0` | Số mục đã chọn. |
| `IsSelectAllEnabled` | `bool` | `true` | Hiện dòng "Chọn tất cả". |
| `SelectAllContent` | `object` | `"Chọn tất cả"` | Nội dung dòng chọn tất cả. |
| `IsAllSelected` | `bool?` (chỉ đọc) | `false` | `true` / `false` / `null` (một phần) — tính trên các mục **đang hiển thị** (sau lọc). |

- Sự kiện `SelectedItemsChanged`.
- Lệnh: `UncheckItemCommand` (nút ✕ trên chip), `ToggleSelectAllCommand`.
- Phương thức: `SelectAllItems()`, `UnselectAllItems()`, `ClearSelection()`, `IsItemChecked(item)`, `SetItemChecked(item, bool)`.
- `IsEditable` luôn là `false`. Bàn phím: ↑/↓ mở danh sách, Space/Enter check/bỏ check mục đang focus. Bấm một mục **không** đóng danh sách.
- "Chọn tất cả" khi đang lọc chỉ chọn các mục khớp bộ lọc.

```xml
<ui:CheckComboBox Width="320"
                  ItemsSource="{Binding Departments}"
                  DisplayMemberPath="Name"
                  SelectedItems="{Binding SelectedDepartments}"
                  DisplayMode="Chips"
                  IsSearchEnabled="True"
                  ui:Element.PlaceholderEnabled="True"
                  ui:Element.Placeholder="Chọn phòng ban" />
```

```csharp
public ObservableCollection<Department> SelectedDepartments { get; } = new();
```

## 3. GridComboBox — danh sách dạng bảng

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `Columns` | `ObservableCollection<DataGridColumn>` | rỗng | Các cột của bảng xổ xuống (khai báo như `DataGrid.Columns`). |
| `AutoGenerateColumns` | `bool` | `true` | Chỉ dùng khi `Columns` rỗng. |
| `DropDownWidth` | `double` | `NaN` | Độ rộng danh sách xổ xuống (NaN = theo độ rộng control, tối thiểu bằng control). |
| `ShowColumnHeaders` | `bool` | `true` | Hiện tiêu đề cột. |
| `DropDownGrid` | `DataGrid?` (chỉ đọc) | | Truy cập DataGrid bên trong (sau khi template được áp). |

- Bấm một dòng hoặc nhấn Enter: chọn dòng (`SelectedItem`) và đóng danh sách.
- Phần hiển thị trong ô dùng `DisplayMemberPath` (hoặc `ItemTemplate`).
- Tìm kiếm / LoadMore hoạt động như ComboBox (LoadMore dùng thanh cuộn của bảng).

```xml
<ui:GridComboBox Width="260" DropDownWidth="520"
                 ItemsSource="{Binding Employees}"
                 DisplayMemberPath="FullName"
                 SelectedItem="{Binding SelectedEmployee}"
                 SearchMemberPath="FullName"
                 IsSearchEnabled="True">
    <ui:GridComboBox.Columns>
        <DataGridTextColumn Header="Mã" Binding="{Binding Code}" Width="80" />
        <DataGridTextColumn Header="Họ tên" Binding="{Binding FullName}" Width="*" />
        <DataGridTextColumn Header="Phòng ban" Binding="{Binding Department.Name}" Width="140" />
    </ui:GridComboBox.Columns>
</ui:GridComboBox>
```

## 4. Style có khoá

| Khoá | Dùng cho |
|---|---|
| `DefaultComboBoxStyle`, `DefaultComboBoxItemStyle` | ComboBox gốc của WPF (giữ giao diện của commit gốc) |
| `DefaultUiComboBoxStyle`, `DefaultCheckComboBoxStyle`, `DefaultGridComboBoxStyle` | Style mặc định của 3 control `ui:` (để `BasedOn` khi tuỳ biến) |

## 5. Còn hạn chế

- Chỉ mới biên dịch (SDK 8, `EnableWindowsTargeting`), **chưa chạy thử trên Windows** — xem checklist trong báo cáo.
- `CheckComboBox` so sánh mục theo `Equals` của đối tượng; nếu ItemsSource được tạo lại (đối tượng mới) thì các mục đã chọn cũ không còn khớp trừ khi model override `Equals`.
