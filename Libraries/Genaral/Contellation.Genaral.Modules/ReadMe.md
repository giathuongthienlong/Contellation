# Contellation.Genaral.Modules

## Tổng quan

Shared Project phân luồng các Shared Project Contellation.Genaral như các gói (packet): mở khi cần dùng, đóng khi không dùng, hoặc áp theo hồ sơ nền tảng (Desktop / Mobile / Web...).

Kết hợp với MSBuild (`Contellation.Genaral.Packages.props` / `.targets`) để vừa lọc biên dịch vừa điều khiển runtime.

## Tính năng chính

- `AppPlatform`: All, Desktop, Mobile, Web, Console, Service, Custom.
- `SharedPackageRouter.ApplyPlatformProfile(AppPlatform.Mobile)` mở Https + QRCoder + phụ thuộc, đóng Servers.
- `OpenPackage` / `ClosePackage` tự xử lý phụ thuộc theo thứ tự topo và phát hiện vòng lặp.
- `RequirePackage` bảo vệ runtime khi gọi API của gói chưa mở.
- An toàn đa luồng (`lock`).

## Cài đặt / Nhúng Shared Project

### Runtime (C#)

```csharp
using Contellation.Genaral.Modules;

var router = new SharedPackageRouter();
router.ApplyPlatformProfile(AppPlatform.Mobile);

bool httpsOpen = router.IsPackageOpen(SharedPackageIds.Https);   // true
bool serversOpen = router.IsPackageOpen(SharedPackageIds.Servers); // false

router.OpenPackage(SharedPackageIds.Servers); // tự mở Interfaces + Converters trước
```

### Biên dịch (MSBuild)

Trong `Contellation.Genaral.csproj` hoặc Directory.Build.props của ứng dụng:

```xml
<PropertyGroup>
  <!-- Mặc định All: build giữ nguyên mọi Shared Project -->
  <ContellationPlatformProfile>Mobile</ContellationPlatformProfile>
</PropertyGroup>
```

Hoặc chọn từng gói:

```xml
<PropertyGroup>
  <ContellationPlatformProfile>Custom</ContellationPlatformProfile>
  <UseContellationHttps>true</UseContellationHttps>
  <UseContellationQRCoder>true</UseContellationQRCoder>
  <UseContellationServers>false</UseContellationServers>
</PropertyGroup>
```

## Ví dụ sử dụng

```csharp
var router = new SharedPackageRouter();
router.ApplyPlatformProfile(AppPlatform.Mobile);

foreach (var package in router.GetOpenPackages())
    Console.WriteLine(package.Id);

router.RequirePackage(SharedPackageIds.QRCoder);
```

## Lưu ý

- Hồ sơ `All` là mặc định để `Contellation.Genaral.csproj` và `Contellation.WPF.slnf` không đổi hành vi build hiện tại.
- Runtime router không tự loại mã đã biên dịch; muốn loại mã ở compile-time hãy dùng `ContellationPlatformProfile` / `UseContellationXxx`.
