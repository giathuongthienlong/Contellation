# Toast — thông báo nổi (`ui:Toast`, `ToastService`)

Thông báo ngắn xuất hiện ở góc cửa sổ hoặc góc màn hình, rồi tự ẩn.

- Có 6 loại: **Success, Info, Warning, Error, Fatal, Ask**.
- Xếp chồng, giới hạn số lượng (`Toast.MaxCount`).
- Tự ẩn sau `Duration`. **Tạm dừng khi rê chuột hoặc focus vào**.
- Có nút đóng, nút hành động tuỳ chọn và hiệu ứng trượt/mờ theo vị trí.
- Gọi được từ luồng bất kỳ: thư viện tự chuyển về luồng UI.
- Không dùng thư viện ngoài.

```xml
xmlns:ui="http://schemas.contellation.com/wpf"
<!-- hoặc -->
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

```csharp
using Contellation.Custom.Controls;
using Contellation.Custom.Enums.Control; // ToastType, ToastPosition, ToastShowMode
```

## 1. Dùng nhanh (không cần khai báo gì trong XAML)

```csharp
Toast.Success("Đã lưu thay đổi");
Toast.Error("Không kết nối được máy chủ");                 // Error mặc định không tự ẩn
Toast.Show("Đang đồng bộ...", ToastType.Info, title: "Đồng bộ", duration: TimeSpan.FromSeconds(3));

// Hỏi xác nhận: trả true để cho phép đóng
Toast.Ask("Xoá 3 bản ghi?", confirmed =>
{
    if (confirmed) DeleteSelected();
    return true;
});

// Thông báo ngoài cửa sổ (góc màn hình, trên mọi cửa sổ)
Toast.InfoGlobal("Có bản cập nhật mới");
```

Khi không truyền `token`, Toast tự tạo **host mặc định** trên cửa sổ đang active: một lớp adorner, mỗi cửa sổ một host. Nó hoạt động với mọi `Window`, không riêng `ui:Window`.

## 2. Đầy đủ với `ToastInfo`

```csharp
Toast.Show(new ToastInfo
{
    Type = ToastType.Warning,
    Title = "Phiên sắp hết hạn",
    Message = "Bạn sẽ bị đăng xuất sau 2 phút.",
    Duration = TimeSpan.FromSeconds(10),
    Position = ToastPosition.BottomRight,
    ActionText = "Gia hạn",
    ActionCommand = ViewModel.RenewCommand,   // hoặc Action = () => Renew()
    StaysOpen = false,                         // null = mặc định theo loại
    ShowCloseButton = true,                    // null = mặc định theo loại
    IconKind = "fa:Clock",                     // đổi icon (chuỗi Kind của Contellation.Icons)
});
```

| `ToastInfo` | Ý nghĩa |
|---|---|
| `Message`, `Title` | Nội dung và tiêu đề. Tiêu đề rỗng thì ẩn. |
| `Type` | `Success`, `Info`, `Warning`, `Error`, `Fatal`, `Ask` |
| `Duration` | Thời gian hiện. `null` = mặc định 6 giây. Thuộc tính cũ `WaitTime` (giây) vẫn dùng được. |
| `StaysOpen` | `true` = không tự ẩn. `null` = theo loại: Error, Fatal và Ask không tự ẩn. |
| `ShowCloseButton` | `null` = theo loại: Fatal và Ask không có nút đóng (Ask đóng bằng nút Đồng ý/Huỷ). |
| `Position` | `TopRight` (mặc định), `TopLeft`, `TopCenter`, `BottomRight`, `BottomLeft`, `BottomCenter`. Áp cho host mặc định và cửa sổ Global. |
| `ActionText` + `Action` / `ActionCommand` (+ `ActionCommandParameter`) | Nút hành động. Bấm xong thì Toast đóng. |
| `ActionBeforeClose` | `Func<bool,bool>`. Với Ask: tham số là kết quả xác nhận. Trả `false` để giữ Toast lại. |
| `ConfirmStr`, `CancelStr` | Chữ trên nút của Ask, mặc định "Đồng ý" / "Huỷ". |
| `ShowDateTime` | Hiện giờ tạo Toast. |
| `Icon` (Geometry), `IconKind`, `IconKey`, `IconBrush`, `IconBrushKey` | Đổi icon và màu icon. |
| `Token` | Hiện trong host đã đăng ký (mục 4). |

Kết quả trả về: `Toast.Show(...)` trả về `Toast?`. Với đối tượng này có thể:

- gọi `toast.Close()`;
- nghe sự kiện `toast.Closed`. Tham số `bool` là kết quả: với Ask, `true` = Đồng ý; các loại khác thường là `false`.

## 3. MVVM — `In_ToastService` / `ToastService`

```csharp
// Đăng ký DI
services.AddSingleton<In_ToastService>(ToastService.Default);

// ViewModel
public class OrderViewModel(In_ToastService toast)
{
    public async Task SaveAsync()
    {
        await _repo.SaveAsync(Order);
        toast.Success("Đã lưu đơn hàng", title: "Hoàn tất");   // gọi từ luồng nền vẫn được
    }
}
```

- `ToastService` có `UseGlobal` (hiện ở góc màn hình), `Token` (host mặc định cho service) và `Position`.
- Khi test ViewModel, thay `In_ToastService` bằng bản giả: không cần UI.

## 4. Host riêng (token) và host mặc định

```xml
<Grid>
    <!-- Host có token: Toast.Success("...", token: "Orders") hiện ở đây -->
    <StackPanel ui:Toast.Token="Orders" ui:Toast.ShowMode="Prepend"
                HorizontalAlignment="Right" VerticalAlignment="Top" Margin="0,8,8,0" />

    <!-- Hoặc chỉ định panel làm host mặc định (thay cho adorner tự tạo) -->
    <StackPanel ui:Toast.IsDefaultHost="True" HorizontalAlignment="Right" VerticalAlignment="Bottom" />
</Grid>
```

- `ShowMode`:
  - `Prepend`: Toast mới nằm trên cùng.
  - `Append`: Toast mới nằm dưới cùng.
- Đổi hoặc xoá token sẽ tự huỷ đăng ký token cũ. Đăng ký bằng code thì dùng `Toast.Register(token, panel)` / `Toast.Unregister(...)`.
- Token chưa đăng ký sẽ **rơi về host mặc định** chứ không bị mất.
- `Toast.Clear(token)` / `Toast.ClearGlobal()` đóng tất cả. Bấm chuột phải vào vùng Toast sẽ có menu "Đóng tất cả" (chữ lấy từ `Toast.ClearAllText`).

## 5. Cấu hình chung (tĩnh)

| Thành viên | Mặc định | Ý nghĩa |
|---|---|---|
| `Toast.MaxCount` | `5` | Số Toast tối đa mỗi host. Vượt quá thì đóng cái cũ nhất, trừ Toast Ask đang chờ trả lời. |
| `Toast.DefaultPosition` | `TopRight` | Vị trí khi `ToastInfo.Position` là null. |
| `Toast.ClearAllText` | `"Đóng tất cả"` | Chữ của mục menu chuột phải "đóng tất cả". |

## 6. Thuộc tính của control `ui:Toast` (dùng khi tự viết template)

`Message`, `Title`, `Type`, `Time`, `TimeFormat` (`"HH:mm:ss"`), `ShowDateTime`, `Icon`, `IconKind`, `IconBrush`, `ShowCloseButton`, `StaysOpen`, `Duration`, `ActionText`, `ActionCommand`, `ActionCommandParameter`, `CancelStr`, `ConfirmStr`, `ShowCountdown`.

Thuộc tính chỉ đọc:

- `RemainingProgress`: 1 → 0, dùng cho thanh đếm ngược.
- `TimeText`.

Template part:

| Part | Kiểu | Bắt buộc |
|---|---|---|
| `PART_GridMain` | `FrameworkElement` | không. Dùng cho hiệu ứng trượt. |
| `PART_ButtonClose` | `ButtonBase` | không |
| `PART_ButtonAction` | `ButtonBase` | không |
| `PART_PanelMore` | `Panel` | không. Chứa nút Đồng ý/Huỷ của Ask. |

Thiếu part nào thì chức năng tương ứng bị bỏ qua, không gây lỗi.

## 7. Style và tuỳ biến

| Khoá | Dùng cho |
|---|---|
| `DefaultToastStyle` (+ style ngầm định) | `ui:Toast` |
| `ToastBaseStyle` | style cơ sở |
| `DefaultToastWindowStyle` | cửa sổ chứa Toast Global (`ToastWindow`) |
| `ToastIconButtonStyle`, `ToastTextButtonStyle` | nút đóng / nút chữ trong template |

Màu theo khoá chủ đề, nên tự đổi theo Light/Dark/HighContrast:

| Loại | Icon | Màu |
|---|---|---|
| Success | `fa:CircleCheck` | `C_SuccessBrush` |
| Info | `fa:CircleInfo` | `C_InfoBrush` |
| Warning | `fa:TriangleExclamation` | `C_WarningBrush` |
| Error | `fa:CircleXmark` | `C_ErrorBrush` |
| Fatal | `fa:Skull` | `C_ErrorBrush` |
| Ask | `fa:CircleQuestion` | `C_AccentBrush` |

Nền dùng `C_PopupBackgroundBrush`, viền `Col_StrokeDefaultBrush`, chữ `C_TextPrimaryBrush`.

```xml
<!-- App.xaml: đổi giao diện mọi Toast -->
<Style BasedOn="{StaticResource DefaultToastStyle}" TargetType="{x:Type ui:Toast}">
    <Setter Property="Width" Value="380" />
    <Setter Property="ShowCountdown" Value="False" />
</Style>
```

## 8. Thay đổi so với bản đầu (commit "thêm controls toast")

- **Sửa lỗi:**
  - không build được (thiếu `ToastType`, sai namespace `ToastInfo`);
  - XAML dùng khoá không tồn tại và `System.Windows.Interactivity` (thư viện ngoài);
  - chưa merge vào `Generic/Contellation.xaml`;
  - `ToastWindow` gọi `DestroyMenu` với HWND;
  - đổi token không huỷ đăng ký cũ;
  - timer chạy tiếp sau khi Toast đã đóng;
  - thiếu `DefaultStyleKey`.
- `GrowlParent` → **`IsDefaultHost`**. Tên cũ vẫn dùng được nhưng là `[Obsolete]`.
- `ToastInfo.StaysOpen` và `ShowCloseButton` đổi sang `bool?` (null = theo loại). `IsCustom` thành `[Obsolete]` và không còn tác dụng.
- `ToastInfo` nằm trong namespace `Contellation.Custom.Controls`.
