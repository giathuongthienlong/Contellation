# Gravatar (`ui:Gravatar`)

Ảnh đại diện dùng ngay: ảnh riêng, ảnh **gravatar.com** theo email, **identicon** hoặc **chữ viết tắt**.

```xml
xmlns:ui="clr-namespace:Contellation.Custom.Controls;assembly=Contellation.Custom"
```

Style: `Gravatars/Gravatar.xaml` (đã merge trong `Generic/Contellation.xaml`). Khoá `DefaultGravatarStyle` (mới, gốc `GravatarBaseStyle`); biến thể `GravatarCircle`, `GravatarCircleImg`.

## Dùng nhanh

```xml
<!-- Ảnh Gravatar theo email; trong lúc tải hoặc email không có Gravatar → identicon -->
<ui:Gravatar Email="{Binding Email}" Size="40" Shape="Circle" />

<!-- Không có ảnh → chữ viết tắt trên nền màu riêng của người đó ("Nguyễn Văn An" → "NA") -->
<ui:Gravatar Email="{Binding Email}" DisplayName="{Binding FullName}" Fallback="Initials" Size="32" Shape="Circle" />

<!-- Chỉ identicon (như trước), không gọi mạng -->
<ui:Gravatar Id="{Binding UserName}" UseGravatarService="False" Shape="Rounded" CornerRadius="8" />

<!-- Ảnh của ứng dụng (ưu tiên cao nhất) -->
<ui:Gravatar Source="{Binding AvatarImage}" Size="64" Shape="Circle" />
```

Thứ tự hiển thị: `Source` → ảnh gravatar.com (`Email`) → `Fallback`. Fallback hiện ngay trong lúc chờ tải nên giao diện không bao giờ trống.

## Thuộc tính

| Thuộc tính | Kiểu | Mặc định | Mô tả |
|---|---|---|---|
| `Email` | `string?` | `null` | Tải ảnh Gravatar (chỉ gửi mã băm SHA-256 của email đã chuẩn hoá). Cũng là hạt giống identicon/chữ viết tắt khi không có `Id`. |
| `Id` | `string?` | `null` | Hạt giống identicon (như trước). |
| `Source` | `ImageSource?` | `null` | Ảnh tự cung cấp. |
| `DisplayName` | `string?` | `null` | Lấy chữ viết tắt. |
| `Initials` | `string?` | `null` | Chữ viết tắt đặt thẳng. |
| `Fallback` | `GravatarFallback` | `Identicon` | `Identicon`, `Initials`, `None`. |
| `Size` | `double` | `72` | Cạnh (Width = Height = Size; đặt Width/Height trực tiếp vẫn được ưu tiên). |
| `Shape` | `GravatarShape` | `Square` | `Square`, `Rounded` (theo `CornerRadius`), `Circle`. |
| `CornerRadius` | `CornerRadius` | `6` | Dùng khi `Shape="Rounded"`. |
| `UseGravatarService` | `bool` | `true` | Tắt để không gọi mạng (ứng dụng offline / chính sách riêng tư). |
| `Rating` | `string` | `g` | Mức nội dung Gravatar (`g`, `pg`, `r`, `x`). |
| `InitialsBackground` / `InitialsForeground` | `Brush` | màu tự sinh / trắng | Màu chữ viết tắt. |
| `Generator` | `In_Gravatar` | `GravatarGenerator` | Bộ sinh identicon (thay được). |
| `IsLoading`, `HasImage`, `ActualInitials`... *(chỉ đọc)* | | | Dùng khi tự viết template. |

`Gravatar.ClearCache()` xoá bộ nhớ đệm ảnh. `Gravatar.GetInitials("john.doe")` → "JD".
`GravatarImageCache.BaseUrl` đổi máy chủ (ví dụ Libravatar hoặc proxy nội bộ).

## Tải ảnh và bộ nhớ đệm

- Tải bằng `HttpClient` dùng chung và giải mã ảnh trên luồng nền, sau đó `Freeze` → UI không bị chặn.
- Xin đúng cỡ theo kích thước × DPI, làm tròn lên mốc (32, 48, 64, 80, 96, 128, …) để các avatar cùng cỡ dùng chung đệm.
- Đệm theo URL dùng chung toàn ứng dụng (tối đa `GravatarImageCache.MaxEntries` = 512): danh sách 100 dòng cùng một email chỉ tải 1 lần.
- Email không có Gravatar (404) được nhớ để khỏi hỏi lại. Lỗi mạng thì không nhớ, lần sau thử lại.
- Không dùng thư viện ngoài (chỉ `System.Net.Http`, `System.Security.Cryptography`, `BitmapImage`).

## Chuyển từ cách cũ

- `GravatarCircle` / `GravatarCircleImg` vẫn dùng được (nay chỉ đặt `Shape="Circle"`, không còn OpacityMask).
- Đặt `Source` **không còn ghi đè `Background`**: ảnh vẽ ở lớp riêng.
- Nền mặc định theo chủ đề (`ControlSubtleBackground`) thay cho `#eeeeee`.
- Identicon của `Id` có ký tự ngoài ASCII (ví dụ tiếng Việt) sẽ **khác trước**: trước đây mọi ký tự đó bị đổi thành `?` nên nhiều người trùng hình; id thuần ASCII giữ nguyên hình.
- `Content` do bạn tự đặt không còn bị ghi đè khi đổi `Id`.
