# Bars — thanh điều hướng, thông báo, tiêu đề

```xml
xmlns:ui="http://schemas.contellation.com/wpf"   <!-- hoặc clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom -->
xmlns:icons="http://schemas.contellation.com/icons"
```

| Control | Thư mục | Hướng dẫn |
|---|---|---|
| `BreadcrumbBar`, `BreadcrumbBarItem` | `Breadcrumb/` | mục 1 |
| `InfoBar` | `Info/` | mục 2 |
| `Snackbar`, `SnackbarPresenter` | `Snack/` | mục 3 |
| `TitleBar` | `TitleBars/` | [TitleBars/ReadMe.md](TitleBars/ReadMe.md) |
| Style cho `StatusBar`, `ToolBar` gốc | `Status/`, `Tool/` | mục 4 |

## 1. BreadcrumbBar — đường dẫn phân cấp

```xml
<ui:BreadcrumbBar ItemsSource="{Binding Path}" ItemClicked="OnCrumbClicked" />
```

```csharp
private void OnCrumbClicked(object sender, BreadcrumbBarItemClickedEventArgs e)
    => ViewModel.NavigateTo(e.Index);          // e.Item = phần tử được bấm
```

- **Thuộc tính:**
  - `Command`: chạy khi bấm một mục, tham số là item.
  - `ItemsSource`, `ItemTemplate`.
  - Phần tử `BreadcrumbBarItem` có `Icon`, `IconMargin`, `IsLast` (chỉ đọc theo vị trí).
- **Sự kiện:** `ItemClicked` (`Item`, `Index`).
- **Style:** `DefaultUiBreadcrumbBarStyle`, `DefaultUiBreadcrumbBarItemStyle`, `DefaultUiBreadcrumbButtonStyle`.
- **Thay đổi:** không còn tự gỡ `Loaded`/`Unloaded` khi bị unload. Trước đây chuyển tab rồi quay lại thì mục cuối không còn được đánh dấu.

## 2. InfoBar — thông báo cố định trong trang

```xml
<ui:InfoBar Title="Mất kết nối" Message="Đang thử kết nối lại..." Severity="Warning"
            IsOpen="{Binding IsOffline}" IsClosable="True" />
```

| Thuộc tính | Ý nghĩa |
|---|---|
| `Title`, `Message` | Tiêu đề, nội dung. `Content` thêm phần tuỳ ý bên dưới. |
| `Severity` | `Informational`, `Success`, `Warning`, `Error`. Icon và màu theo khoá `C_InfoBrush`, `C_SuccessBrush`, `C_WarningBrush`, `C_ErrorBrush`. |
| `IsOpen` | Hiện/ẩn, binding hai chiều. Nút đóng đặt về `false`. |
| `IsClosable` | Có nút đóng. |

Style: `DefaultInfoBarStyle`.

## 3. Snackbar — thông báo tạm thời đáy cửa sổ

Đặt **một** `SnackbarPresenter` trong cửa sổ hoặc trang, rồi hiện snackbar qua presenter đó.

```xml
<Grid>
    <!-- nội dung trang -->
    <snack:SnackbarPresenter x:Name="SnackbarHost" VerticalAlignment="Bottom" Margin="24"
        xmlns:snack="clr-namespace:Contellation.Custom.Controls.Bars.Snack;assembly=Contellation.Custom" />
</Grid>
```

```csharp
SnackbarHost.Show("Đã lưu", "Dữ liệu đã được lưu", "fa:CircleCheck", TimeSpan.FromSeconds(3));

// hoặc tự tạo
var bar = new Snackbar(SnackbarHost) { Title = "Lỗi", Content = "Không gửi được", Icon = "fa:CircleXmark" };
bar.Show(immediately: true);
```

- **Snackbar:** `Title`, `TitleTemplate`, `Content`, `Icon` (chuỗi Kind), `Timeout` (mặc định 2 giây), `IsCloseButtonEnabled`, `ContentForeground`, `SlideTransform`.
- **Sự kiện:** `Opened`, `Closed`.
- **Presenter:**
  - `Show(...)` (mới);
  - `AddToQue(snackbar)`: xếp hàng;
  - `ImmediatelyDisplay(snackbar)`: hiện ngay, đẩy cái đang hiện đi;
  - `HideCurrent()`.
- **Style:** `DefaultSnackbarStyle`. Màu theo chủ đề: Dark và HighContrast ghi đè các khoá `Col_*`.
- **Thay đổi:**
  - Trước đây đóng snackbar thì hàng đợi dừng hẳn. Nay tự chuyển sang snackbar kế tiếp.
  - Trước đây nạp lại trang thì ném `ObjectDisposedException`. Đã sửa.
  - `ImmediatelyDisplay` không còn chạy song song với hàng đợi.
- `SnackbarPresenter` nằm ở namespace `Contellation.Custom.Controls.Bars.Snack`. Đây là ngoại lệ đã ghi trong `CODING_CONVENTIONS.md`, giữ để không vỡ API.

## 4. StatusBar, ToolBar gốc

- `StatusBar`: gán `Style="{StaticResource DefaultStatusBarStyle}"`.
- `ToolBar`: các nút, CheckBox, TextBox... **bên trong** một `ToolBar` tự nhận style của thư viện qua `ToolBar.ButtonStyleKey`, ... Grip dùng `C_TextSecondaryBrush`.
