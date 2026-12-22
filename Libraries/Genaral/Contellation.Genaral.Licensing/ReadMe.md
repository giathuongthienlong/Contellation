# Contellation.Genaral.Licensing

## Tổng quan

Shared Project sinh tệp `LICENSE` và phần đầu tệp mã nguồn (SPDX/copyright) cho dự án Contellation, viết thuần .NET BCL (0 thư viện ngoài).

## Tính năng chính

- Hỗ trợ MIT, Apache-2.0, BSD-2/3, GPL-3.0, LGPL-3.0, MPL-2.0, Unlicense và Proprietary.
- `LicenseOptions` tự kiểm tra hợp lệ bằng `Contellation.Genaral.Validations`.
- Sinh dòng copyright theo năm đơn hoặc dải năm (`2024-2026`).
- Ghi tệp `LICENSE` UTF-8 không BOM (`WriteLicenseFile` / `WriteLicenseFileAsync`).
- Sinh phần đầu tệp mã nguồn ngắn gọn (`GenerateFileHeader`).

## Cài đặt / Nhúng Shared Project

Bật sẵn trong `Contellation.Genaral.csproj` (`UseContellationLicensing = true`). Có phụ thuộc biên dịch vào `Contellation.Genaral.Validations`.

```xml
<PropertyGroup>
  <UseContellationLicensing>true</UseContellationLicensing>
  <UseContellationValidations>true</UseContellationValidations>
</PropertyGroup>
```

## Ví dụ sử dụng

```csharp
using Contellation.Genaral.Licensing;

var options = new LicenseOptions
{
    LicenseType = LicenseType.Mit,
    AuthorName = "Gia Cac Thien Long",
    Year = 2026,
    ProjectName = "Contellation",
    ContactEmail = "owner@example.com"
};

string text = LicenseGenerator.Generate(options);
string header = LicenseGenerator.GenerateFileHeader(options); // // SPDX-License-Identifier: MIT
string path = LicenseGenerator.WriteLicenseFile(@"D:\Repos\Contellation", options, overwrite: true);
```

## Lưu ý

- GPL/LGPL/MPL sinh bản tóm tắt + liên kết văn bản đầy đủ chính thức (đặc biệt phù hợp với tệp LICENSE của repo).
- Proprietary dùng để bảo lưu mọi quyền; hãy điền `CustomTerms` nếu cần điều khoản thương mại riêng.
