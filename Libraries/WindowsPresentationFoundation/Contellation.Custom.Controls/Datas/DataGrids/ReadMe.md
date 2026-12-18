# DataGrid — phân trang, LoadMore, nhóm, lọc cột

`ui:DataGrid` (kế thừa `System.Windows.Controls.DataGrid`, port từ FilterDataGrid) giữ nguyên **bộ lọc theo cột** cũ và thêm:

- **Phân trang** phía client (tự cắt trang) hoặc phía server (ứng dụng tải từng trang), có thanh điều hướng đầu/trước/sau/cuối và chọn số dòng/trang.
- **LoadMore**: cuộn gần cuối thì yêu cầu tải thêm (cuộn vô hạn), có dòng "Đang tải...".
- **Nhóm (GroupBy)** theo một hoặc nhiều thuộc tính, tiêu đề nhóm mở/thu được, có số dòng của nhóm.

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

Thanh phân trang và dòng "đang tải" nằm trong template `DefaultUiDataGridStyle` (style mặc định của `ui:DataGrid`).

## 1. Phân trang

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `PagingMode` | `DataGridPagingMode` | `None` | `None` – không phân trang; `Client` – control tự cắt trang từ ItemsSource; `Server` – ứng dụng tải trang khi `PageChanged`. |
| `PageSize` | `int` | `20` | Số dòng/trang (≥ 1). Hai chiều. |
| `CurrentPage` | `int` | `1` | Trang hiện tại, đếm từ 1, tự giới hạn trong `[1, TotalPages]`. Hai chiều. |
| `TotalItems` | `int` | `0` | Tổng số dòng. Client: control tự tính (sau lọc). **Server: ứng dụng gán** (tổng trên server). |
| `TotalPages` | `int` (chỉ đọc) | `1` | Tổng số trang. |
| `PageSizes` | `IEnumerable` | `10, 20, 50, 100` | Các lựa chọn trong ô "Số dòng/trang". |
| `PageInfoFormat` | `string` | `"Trang {0}/{1} · {2} dòng"` | `{0}` trang, `{1}` tổng trang, `{2}` tổng dòng. |
| `PageInfoText` | `string` (chỉ đọc) | | Chuỗi đang hiển thị. |
| `PageSizeLabel` | `object` | `"Số dòng/trang:"` | Nhãn ô chọn số dòng. |
| `PageChangedCommand` | `ICommand?` | `null` | Gọi khi đổi trang / đổi số dòng; tham số là `DataGridPageChangedEventArgs`. |

- Sự kiện `PageChanged` (`DataGridPageChangedEventArgs`: `CurrentPage`, `PageSize`, `Skip`).
- Phương thức: `GoToPage(n)`, `FirstPage()`, `PreviousPage()`, `NextPage()`, `LastPage()`, `RefreshPaging()`.
- Lệnh định tuyến (dùng cho nút tự làm): `ui:DataGrid.FirstPageCommand`, `PreviousPageCommand`, `NextPageCommand`, `LastPageCommand`.
- Client: lọc cột và sắp xếp áp dụng trên **toàn bộ** dữ liệu rồi mới cắt trang; đổi bộ lọc thì về trang 1. Số thứ tự dòng (`ShowRowsCount`) chạy tiếp theo trang (trang 2 bắt đầu từ 21...). Danh sách giá trị trong popup lọc lấy từ toàn bộ dữ liệu, không chỉ trang hiện tại.
- Server: control **không** cắt dữ liệu; ItemsSource chỉ nên chứa trang hiện tại.

### Ví dụ — phân trang client

```xml
<ui:DataGrid ItemsSource="{Binding Orders}" AutoGenerateColumns="False"
             PagingMode="Client" PageSize="50">
    <ui:DataGrid.Columns>
        <DataGridTextColumn Header="Mã" Binding="{Binding Code}" />
        <DataGridTextColumn Header="Khách hàng" Binding="{Binding Customer}" Width="*" />
    </ui:DataGrid.Columns>
</ui:DataGrid>
```

### Ví dụ — phân trang server

```xml
<ui:DataGrid ItemsSource="{Binding PageRows}"
             PagingMode="Server"
             PageSize="{Binding PageSize}"
             CurrentPage="{Binding Page}"
             TotalItems="{Binding Total}"
             PageChangedCommand="{Binding LoadPageCommand}" />
```

```csharp
// LoadPageCommand nhận DataGridPageChangedEventArgs
async Task LoadPageAsync(DataGridPageChangedEventArgs e)
{
    var result = await _api.GetOrdersAsync(skip: e.Skip, take: e.PageSize);
    PageRows = new ObservableCollection<Order>(result.Items);
    Total = result.TotalCount;      // để control tính TotalPages
}
// Lần tải đầu: gọi LoadPageAsync cho trang 1 khi mở màn hình (control không tự gọi lúc khởi tạo).
```

## 2. LoadMore (cuộn vô hạn)

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `IsLoadMoreEnabled` | `bool` | `false` | Bật LoadMore. |
| `HasMoreItems` | `bool` | `true` | Còn dữ liệu. Đặt `false` khi hết. |
| `IsLoadingMore` | `bool` | `false` | Hai chiều. Control đặt `true` khi yêu cầu; **ứng dụng đặt lại `false`** khi xong. Khi `true` hiện dòng "đang tải". |
| `LoadMoreThreshold` | `double` | `5` | Còn bao nhiêu **dòng** tới cuối thì yêu cầu tải. |
| `LoadMoreCommand` | `ICommand?` | `null` | Lệnh tải thêm. |
| `LoadMoreCommandParameter` | `object?` | `null` | Để trống thì truyền số dòng đang có (`Items.Count`) — tiện làm `skip`. |
| `LoadingContent` | `object` | `"Đang tải..."` | Nội dung dòng đang tải. |

Sự kiện `LoadMore`, phương thức `RequestLoadMore()`. Nếu dữ liệu đầu tiên chưa đủ lấp đầy khung, control tự yêu cầu tải tiếp.

```xml
<ui:DataGrid ItemsSource="{Binding Logs}"
             IsLoadMoreEnabled="True"
             HasMoreItems="{Binding HasMore}"
             IsLoadingMore="{Binding IsLoading}"
             LoadMoreCommand="{Binding LoadMoreLogsCommand}" />
```

```csharp
async Task LoadMoreLogsAsync(int skip)
{
    var page = await _api.GetLogsAsync(skip, take: 100);
    foreach (var log in page) Logs.Add(log);
    HasMore = page.Count == 100;
    IsLoading = false;
}
```

Không nên bật LoadMore cùng `PagingMode="Client"`.

## 3. Nhóm (GroupBy)

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `GroupBy` | `string?` | `null` | Tên thuộc tính để nhóm; nhiều cấp thì ngăn bằng `,` hoặc `;` (ví dụ `"Region, City"`). |
| `IsGroupExpanded` | `bool` | `true` | Trạng thái mở/thu mặc định của các nhóm. |
| `ShowGroupCount` | `bool` | `true` | Hiện số dòng của nhóm bên cạnh tên. |
| `GroupHeaderTemplate` | `DataTemplate?` | `null` | Template tiêu đề nhóm; DataContext là `CollectionViewGroup` (`Name`, `ItemCount`, `Items`). Trống thì hiện `Name`. |

- Phương thức `ExpandAllGroups()`, `CollapseAllGroups()`; lệnh `ui:DataGrid.ExpandAllGroupsCommand`, `CollapseAllGroupsCommand`.
- Nếu bạn tự khai báo `<DataGrid.GroupStyle>` thì control dùng GroupStyle của bạn; nếu không, control tự thêm style `DefaultDataGridGroupItemStyle` (tiêu đề có mũi tên mở/thu).
- Khi nhóm, control bật `VirtualizingPanel.IsVirtualizingWhenGrouping` để giữ hiệu năng.
- Có thể dùng chung với phân trang client (nhóm trong phạm vi trang hiện tại).

```xml
<ui:DataGrid ItemsSource="{Binding Employees}" GroupBy="Department">
    <ui:DataGrid.GroupHeaderTemplate>
        <DataTemplate>
            <TextBlock>
                <Run Text="Phòng: " /><Run Text="{Binding Name, Mode=OneWay}" FontWeight="Bold" />
            </TextBlock>
        </DataTemplate>
    </ui:DataGrid.GroupHeaderTemplate>
</ui:DataGrid>

<Button Content="Thu gọn tất cả" Command="{x:Static ui:DataGrid.CollapseAllGroupsCommand}" CommandTarget="{Binding ElementName=grid}" />
```

## 4. Bộ lọc cột (giữ nguyên) và thay đổi khác

- Bộ lọc theo cột, lưu/tải preset, `ShowStatusBar`, `ShowRowsCount`, `FilterLanguage`... giữ nguyên như FilterDataGrid.
- Tiêu đề cột nay hiện **mũi tên sắp xếp** (tăng/giảm) khi cột đang được sắp xếp.
- Các glyph FontAwesome dạng ký tự trong popup lọc, nút lọc, ô check đã chuyển sang `icons:Icon` (trước đây biểu tượng chế độ tìm "bắt đầu bằng" không có FontFamily nên hiện ô vuông).
- Sửa lỗi: `FilterPopupBackground` do ứng dụng gán bị ghi đè thành trắng khi grid được nạp; nay chỉ gán mặc định (`C_PopupBackgroundBrush` của chủ đề) khi chưa có giá trị.
- Sửa lỗi: style `DefaultDataGridCellsPresenterStyle` có template sai kiểu (`DataGridColumnHeadersPresenter`) — sẽ lỗi khi dùng.

## 5. Lưu ý

- Thanh trạng thái (`ShowStatusBar`) hiển thị số dòng **đang hiện**; khi phân trang client, đó là số dòng của trang. Tổng dòng xem ở `TotalItems` / thanh phân trang.
- Chỉ mới biên dịch, **chưa chạy thử trên Windows**.
