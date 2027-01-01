# Contellation.Genaral

## Tổng quan

`Contellation.Genaral` là thư viện dùng chung của repo Contellation. Các project khác (DTO, DAL, BLL, API, WPF, MAUI) tham chiếu project này để dùng lại phần kết nối HTTP, SQL Server, mã QR, cấu hình XML, kiểm tra dữ liệu, phân luồng Shared Project và sinh LICENSE.

Mã nguồn được tách thành các **Shared Project** (`.shproj` / `.projitems`) và được gom vào một assembly khi build `Contellation.Genaral.csproj`.

## Tính năng chính

| Shared Project | Nội dung |
|---|---|
| [Interfaces](../Contellation.General.Interfaces/) | Interface tiền tố `In_`: `In_XML`, `In_HttpConnect`, `In_Connect`, `In_SqlExecute`, `In_QRCode`. |
| [Extensions](../Contellation.General.Extensions/) | `OnChanged` (`INotifyPropertyChanged`) và extension hỗ trợ QRCoder. |
| [Converters](../Contellation.General.Converters/) | `ClassToArray`, `TypeData` (class ↔ DataTable). |
| [Exceptions](../Contellation.General.Exceptions/) | Ngoại lệ chuyên biệt của QRCoder. |
| [Enums](../Contellation.Genaral.Enums/) | Enum Https / QRCoder. |
| [Structs](../Contellation.Genaral.Structs/) | Struct hỗ trợ QRCoder. |
| [Helpers](../Contellation.Genaral.Heplers/ReadMe.md) | Config XML (`XML` / `In_XML`), chuyển đối tượng sang kiểu `T` (`ObjectMapper`). |
| [Https](../Contellation.Genaral.Https/) | Client HTTP/JSON thuần BCL. |
| [QRCoder](../Contellation.Genaral.QRCoder/) | Tạo mã QR (PNG/SVG/Base64). |
| [Servers](../Contellation.Genaral.Servers/) | SQL Server qua MS-TDS 7.4 thuần BCL. |
| [Validations](../Contellation.Genaral.Validations/) | Kiểm tra class/model bằng Attribute. |
| [Licensing](../Contellation.Genaral.Licensing/) | Sinh tệp `LICENSE` và header SPDX. |
| [Modules](../Contellation.Genaral.Modules/) | Phân luồng Shared Project theo nền tảng. |

Quy ước viết code: [CODING_CONVENTIONS.md](../CODING_CONVENTIONS.md).

## Cài đặt / Nhúng Shared Project

Tham chiếu project:

```xml
<ProjectReference Include="..\..\Libraries\Genaral\Contellation.Genaral\Contellation.Genaral.csproj" />
```

### Phân luồng theo nền tảng (MSBuild)

Mặc định `ContellationPlatformProfile=All` (giữ nguyên mọi Shared Project). Ví dụ chỉ lấy gói Mobile:

```xml
<PropertyGroup>
  <ContellationPlatformProfile>Mobile</ContellationPlatformProfile>
</PropertyGroup>
```

Hoặc tự chọn:

```xml
<PropertyGroup>
  <ContellationPlatformProfile>Custom</ContellationPlatformProfile>
  <UseContellationHttps>true</UseContellationHttps>
  <UseContellationQRCoder>true</UseContellationQRCoder>
  <UseContellationValidations>true</UseContellationValidations>
  <UseContellationServers>false</UseContellationServers>
</PropertyGroup>
```

Chi tiết: `Contellation.Genaral.Packages.props` / `.targets` và ReadMe của [Modules](../Contellation.Genaral.Modules/).

## Ví dụ sử dụng

```csharp
using Contellation.Genaral.Validations;
using Contellation.Genaral.Licensing;
using Contellation.Genaral.Modules;

ValidationSummary summary = ClassValidator.Validate(dto);
summary.ThrowIfInvalid();

LicenseGenerator.WriteLicenseFile(repoRoot, new LicenseOptions
{
    LicenseType = LicenseType.Mit,
    AuthorName = "Gia Cac Thien Long",
    Year = 2026,
    ProjectName = "Contellation"
}, overwrite: true);

var router = new SharedPackageRouter();
router.ApplyPlatformProfile(AppPlatform.Mobile);
```

## Lưu ý

| Mục | Giá trị |
|---|---|
| Target framework | `net6.0` |
| Ngôn ngữ | C# 12, nullable, implicit usings |
| Gói NuGet hiện có | `Microsoft.Extensions.DependencyInjection` 6.0.2 |
| SQL | Không còn `System.Data.SqlClient`; dùng TDS thuần BCL trong Servers |

Bản ứng dụng di động dùng project riêng `Libraries/Genaral/Contellation.Genaral.Mobile/Contellation.Genaral.Mobile.csproj`, cố định hồ sơ Mobile và có thư mục `bin/`/`obj/` riêng, để Visual Studio và CLI build giống nhau.

Các tệp thử nghiệm SqlClient cũ (commit `3d1ca58`) đã gỡ khỏi `.projitems` và **không được đụng tới**.
