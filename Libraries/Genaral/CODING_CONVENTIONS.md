# Quy ước viết code — thư viện Contellation.Genaral

Áp dụng cho mọi Shared Project trong `Libraries/Genaral`. Các project này là shared project (`.projitems`) gộp thành **một** assembly `Contellation.Genaral`.

Tài liệu này **đồng nhất** với `Libraries/WindowsPresentationFoundation/CODING_CONVENTIONS.md` về phong cách C# (đặt tên, comment, XML doc, ReadMe), đồng thời bổ sung quy ước riêng của Genaral (Shared Project, 0 thư viện ngoài SQL/HTTP, tiền tố `In_`, phân luồng gói).

- Code mới phải theo đúng tài liệu này.
- Code cũ được sửa dần. Khi sửa, chỉ đổi tên những gì **an toàn**: thành viên `private`/`internal`. API `public` thì giữ tên cũ làm alias `[Obsolete]` (mục 3.4 của bản WPF / mục 3.4 dưới đây).

---

## 1. Nguyên tắc chung

1. **Mọi thay đổi code đều có comment giải thích *vì sao*.** Áp dụng cho code thêm, sửa hay xoá, ví dụ `// Sửa: ... vì ...` hoặc `// Thêm mới: ...`. Riêng code bị xoá thì để lại một dòng comment ở chỗ cũ: đã xoá gì và vì sao. Tài liệu (`.md`) không cần comment kiểu đó.
2. **Không dùng thư viện ngoài cho phần lõi Genaral mới.** SQL Server dùng trình điều khiển MS-TDS thuần BCL trong `Contellation.Genaral.Servers`; HTTP dùng `HttpClient` BCL; Validations / Licensing / Modules chỉ dùng BCL.
   - Nếu bắt buộc phải dùng tạm một gói NuGet, ghi rõ trong ReadMe: lý do, phạm vi và **kế hoạch thay bằng code nội bộ**.
3. **Comment và `<summary>` viết tiếng Việt.**
4. **Không đổi hành vi ngầm** của API công khai đang được Cores/Systems dùng. Thay đổi có ảnh hưởng phải ghi trong comment và mục "Lưu ý" / "Thay đổi" của ReadMe.
5. Bật `Nullable` và `ImplicitUsings` trên `Contellation.Genaral.csproj`.

## 2. Thư mục và file

| Quy tắc | Ví dụ |
|---|---|
| Mỗi Shared Project một thư mục con dưới `Libraries/Genaral` | `Contellation.Genaral.Https/` |
| Có đủ `.shproj` + `.projitems` | `Contellation.Genaral.Https.shproj` |
| Một kiểu `public` mỗi file, tên file = tên kiểu | `HttpConnect.cs`, `ClassValidator.cs` |
| Lớp lớn tách `partial` theo phần việc | `QuerySQLServer.Parameterized.cs` |
| Enum / interface / struct tách project riêng theo nhóm | `Enums/Https/E_Api.cs`, `Interfaces/Https/In_HttpConnect.cs` |
| Mỗi file `.cs` phải có `<Compile>` trong `.projitems` | thiếu thì không được biên dịch vào assembly |
| Mỗi Shared Project (hoặc nhóm) có `ReadMe.md` tiếng Việt | mục 8 |

## 3. Đặt tên

### 3.1 C#

| Thành phần | Kiểu chữ | Ví dụ |
|---|---|---|
| Lớp, struct, enum, phương thức, thuộc tính, sự kiện | PascalCase | `HttpConnect`, `Validate`, `IsValid` |
| Interface mới | tiền tố `In_` + PascalCase | `In_HttpConnect`, `In_ClassValidator` |
| Trường `private` (kể cả `static`) | `_camelCase` | `_httpClient`, `_errors` |
| Hằng `const`, `static readonly` công khai | PascalCase | `DefaultPixelsPerModule` |
| Tham số, biến cục bộ | camelCase, **không** dùng `_` | `bearerToken`, `instance` |
| Callback / handler | `OnXxx` | `OnPropertyChanged` |

- Interface cũ đã xuất bản giữ nguyên tên; không đổi tiền tố nếu đã là `In_`.
- **Đổi so với thói quen cũ trong một số API Genaral:** trước đây một số tham số công khai dùng tiền tố `_` (`_bearerToken`). Chuẩn hiện tại là **camelCase**. API cũ giữ nguyên chữ ký để không phá named-argument; API mới viết camelCase.

### 3.4 Đổi tên API công khai

Khi bắt buộc đổi tên thành viên `public`:

1. Đặt tên mới đúng chuẩn.
2. Giữ tên cũ với `[Obsolete("Dùng Xxx thay thế.")]` chuyển tiếp sang tên mới.
3. Ghi chú trong ReadMe mục "Thay đổi".

## 4. XML documentation

- Mọi kiểu / thành viên `public` có `<summary>` tiếng Việt.
- Tham số quan trọng có `<param>`; giá trị trả về có `<returns>` khi không hiển nhiên.
- Ví dụ ngắn dùng `<example><code>` khi API là điểm vào chính (HttpConnect, ClassValidator, LicenseGenerator, SharedPackageRouter).

## 5. Shared Project và phân luồng gói

1. Mặc định `ContellationPlatformProfile=All` — build hiện tại không đổi.
2. Muốn lọc biên dịch theo nền tảng: đặt `ContellationPlatformProfile` (`Mobile`, `Desktop`, `Web`, `Minimal`, `Custom`) hoặc từng cờ `UseContellationHttps`, `UseContellationQRCoder`, ...
3. Symbol điều kiện tương ứng: `CONTELLATION_MODULE_HTTPS`, `CONTELLATION_MODULE_QRCODER`, ...
4. Runtime: dùng `Contellation.Genaral.Modules.SharedPackageRouter` để mở/đóng gói theo `AppPlatform`.
5. Không đụng các tệp SqlClient thử nghiệm đã gỡ khỏi `.projitems` (commit `3d1ca58`).

## 6. Bảo mật và I/O

- Không ghi mật khẩu / token vào log hoặc `ToString()` công khai.
- Chuỗi kết nối SQL: dùng `SqlServerOptions` / helper thoát ký tự; ưu tiên truy vấn tham số hóa.
- Ghi tệp cấu hình / LICENSE: UTF-8; với LICENSE mặc định **không BOM**.

## 7. MVVM / DI

- API tĩnh tiện dụng (`ClassValidator`, `LicenseGenerator`, `QRCodeHelper`) nên có thêm **interface + lớp dịch vụ** khi cần tiêm DI (`In_ClassValidator` / `ClassValidatorService`, `In_QRCode` / `QRCodeService`).

## 8. ReadMe của Shared Project

Mỗi `ReadMe.md` (tiếng Việt) theo cấu trúc:

1. **Tiêu đề** — tên Shared Project;
2. **Tổng quan** — dùng khi nào;
3. **Tính năng chính**;
4. **Cài đặt / Nhúng Shared Project** (kể cả cờ `UseContellationXxx` nếu có);
5. **Ví dụ sử dụng** (C#; thêm MSBuild nếu liên quan Packages);
6. **Lưu ý** / thay đổi so với bản cũ.

Mục lục chung nằm ở `Contellation.Genaral/ReadMe.md`.

## 9. Kiểm tra trước khi đẩy code

```bash
dotnet build Libraries/Genaral/Contellation.Genaral/Contellation.Genaral.csproj -p:EnableWindowsTargeting=true
dotnet build Contellation.WPF.slnf -p:EnableWindowsTargeting=true
# hồ sơ Mobile (loại Servers)
dotnet build Libraries/Genaral/Contellation.Genaral/Contellation.Genaral.csproj -p:EnableWindowsTargeting=true -p:ContellationPlatformProfile=Mobile
```

- Cần đạt **0 lỗi**.
- Không thêm cảnh báo mới ở file mình sửa.
- Mọi file mới đã có trong `.projitems` / `.targets`.
