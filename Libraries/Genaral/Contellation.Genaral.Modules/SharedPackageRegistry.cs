// Thêm mới: Đăng ký sẵn đồ thị phụ thuộc và hồ sơ nền tảng của toàn bộ Shared Project Contellation.Genaral.
namespace Contellation.Genaral.Modules
{
    /// <summary>
    /// Bộ đăng ký mô tả các Shared Project Contellation.Genaral kèm quan hệ phụ thuộc và hồ sơ nền tảng.
    /// </summary>
    public static class SharedPackageRegistry
    {
        /// <summary>
        /// Tạo bản đăng ký mặc định của toàn bộ Shared Project trong <c>Libraries/Genaral</c>.
        /// </summary>
        public static IReadOnlyList<SharedPackageDescriptor> CreateDefaultPackages()
        {
            return new[]
            {
                new SharedPackageDescriptor(
                    SharedPackageIds.Interfaces,
                    "Interfaces",
                    "Giao diện tiền tố In_ dùng chung cho DI và kiểm thử.",
                    dependencies: null,
                    supportedPlatforms: new[] { AppPlatform.All, AppPlatform.Desktop, AppPlatform.Mobile, AppPlatform.Web, AppPlatform.Console, AppPlatform.Service }),

                new SharedPackageDescriptor(
                    SharedPackageIds.Enums,
                    "Enums",
                    "Các enum dùng chung (Https, QRCoder...).",
                    dependencies: null,
                    supportedPlatforms: new[] { AppPlatform.All, AppPlatform.Desktop, AppPlatform.Mobile, AppPlatform.Web, AppPlatform.Console, AppPlatform.Service }),

                new SharedPackageDescriptor(
                    SharedPackageIds.Structs,
                    "Structs",
                    "Các struct hỗ trợ QRCoder.",
                    dependencies: new[] { SharedPackageIds.Enums },
                    supportedPlatforms: new[] { AppPlatform.All, AppPlatform.Desktop, AppPlatform.Mobile, AppPlatform.Web, AppPlatform.Console }),

                new SharedPackageDescriptor(
                    SharedPackageIds.Exceptions,
                    "Exceptions",
                    "Các ngoại lệ chuyên biệt của QRCoder.",
                    dependencies: null,
                    supportedPlatforms: new[] { AppPlatform.All, AppPlatform.Desktop, AppPlatform.Mobile, AppPlatform.Web, AppPlatform.Console }),

                new SharedPackageDescriptor(
                    SharedPackageIds.Extensions,
                    "Extensions",
                    "OnChanged và các extension hỗ trợ QRCoder/Helpers.",
                    dependencies: null,
                    supportedPlatforms: new[] { AppPlatform.All, AppPlatform.Desktop, AppPlatform.Mobile, AppPlatform.Web, AppPlatform.Console, AppPlatform.Service }),

                new SharedPackageDescriptor(
                    SharedPackageIds.Converters,
                    "Converters",
                    "Chuyển đổi class <-> mảng/DataTable phục vụ Servers và UI.",
                    dependencies: null,
                    supportedPlatforms: new[] { AppPlatform.All, AppPlatform.Desktop, AppPlatform.Web, AppPlatform.Console, AppPlatform.Service }),

                new SharedPackageDescriptor(
                    SharedPackageIds.Helpers,
                    "Helpers",
                    "Config XML và tiện ích cấu hình ứng dụng.",
                    dependencies: new[] { SharedPackageIds.Interfaces },
                    supportedPlatforms: new[] { AppPlatform.All, AppPlatform.Desktop, AppPlatform.Console, AppPlatform.Service, AppPlatform.Web }),

                new SharedPackageDescriptor(
                    SharedPackageIds.Https,
                    "Https",
                    "Client HTTP/JSON thuần .NET cho gọi API.",
                    dependencies: new[] { SharedPackageIds.Interfaces, SharedPackageIds.Enums },
                    supportedPlatforms: new[] { AppPlatform.All, AppPlatform.Desktop, AppPlatform.Mobile, AppPlatform.Web, AppPlatform.Console, AppPlatform.Service }),

                new SharedPackageDescriptor(
                    SharedPackageIds.QRCoder,
                    "QRCoder",
                    "Tạo mã QR (PNG/SVG/Base64) không dùng GDI+.",
                    dependencies: new[]
                    {
                        SharedPackageIds.Interfaces,
                        SharedPackageIds.Enums,
                        SharedPackageIds.Structs,
                        SharedPackageIds.Exceptions,
                        SharedPackageIds.Extensions
                    },
                    supportedPlatforms: new[] { AppPlatform.All, AppPlatform.Desktop, AppPlatform.Mobile, AppPlatform.Web, AppPlatform.Console }),

                new SharedPackageDescriptor(
                    SharedPackageIds.Servers,
                    "Servers",
                    "Kết nối SQL Server qua trình điều khiển MS-TDS 7.4 thuần .NET.",
                    dependencies: new[] { SharedPackageIds.Interfaces, SharedPackageIds.Converters },
                    supportedPlatforms: new[] { AppPlatform.All, AppPlatform.Desktop, AppPlatform.Web, AppPlatform.Console, AppPlatform.Service }),

                new SharedPackageDescriptor(
                    SharedPackageIds.Validations,
                    "Validations",
                    "Kiểm tra class/model dựa trên Attribute.",
                    dependencies: null,
                    supportedPlatforms: new[] { AppPlatform.All, AppPlatform.Desktop, AppPlatform.Mobile, AppPlatform.Web, AppPlatform.Console, AppPlatform.Service }),

                new SharedPackageDescriptor(
                    SharedPackageIds.Licensing,
                    "Licensing",
                    "Sinh tệp LICENSE và phần đầu tệp mã nguồn SPDX.",
                    dependencies: new[] { SharedPackageIds.Validations },
                    supportedPlatforms: new[] { AppPlatform.All, AppPlatform.Desktop, AppPlatform.Console, AppPlatform.Service }),

                new SharedPackageDescriptor(
                    SharedPackageIds.Modules,
                    "Modules",
                    "Bộ phân luồng Shared Project theo nền tảng ứng dụng.",
                    dependencies: null,
                    supportedPlatforms: new[] { AppPlatform.All, AppPlatform.Desktop, AppPlatform.Mobile, AppPlatform.Web, AppPlatform.Console, AppPlatform.Service })
            };
        }

        /// <summary>
        /// Trả về danh sách Id gói được mở mặc định theo hồ sơ nền tảng <paramref name="platform"/>.
        /// </summary>
        public static IReadOnlyList<string> GetDefaultPackageIdsForPlatform(AppPlatform platform)
        {
            return platform switch
            {
                AppPlatform.All => CreateDefaultPackages().Select(p => p.Id).ToArray(),

                AppPlatform.Mobile => new[]
                {
                    SharedPackageIds.Modules,
                    SharedPackageIds.Validations,
                    SharedPackageIds.Interfaces,
                    SharedPackageIds.Enums,
                    SharedPackageIds.Structs,
                    SharedPackageIds.Exceptions,
                    SharedPackageIds.Extensions,
                    SharedPackageIds.Https,
                    SharedPackageIds.QRCoder
                },

                AppPlatform.Desktop => new[]
                {
                    SharedPackageIds.Modules,
                    SharedPackageIds.Validations,
                    SharedPackageIds.Licensing,
                    SharedPackageIds.Interfaces,
                    SharedPackageIds.Enums,
                    SharedPackageIds.Structs,
                    SharedPackageIds.Exceptions,
                    SharedPackageIds.Extensions,
                    SharedPackageIds.Converters,
                    SharedPackageIds.Helpers,
                    SharedPackageIds.Https,
                    SharedPackageIds.QRCoder,
                    SharedPackageIds.Servers
                },

                AppPlatform.Web => new[]
                {
                    SharedPackageIds.Modules,
                    SharedPackageIds.Validations,
                    SharedPackageIds.Interfaces,
                    SharedPackageIds.Enums,
                    SharedPackageIds.Structs,
                    SharedPackageIds.Exceptions,
                    SharedPackageIds.Extensions,
                    SharedPackageIds.Converters,
                    SharedPackageIds.Helpers,
                    SharedPackageIds.Https,
                    SharedPackageIds.QRCoder,
                    SharedPackageIds.Servers
                },

                AppPlatform.Console or AppPlatform.Service => new[]
                {
                    SharedPackageIds.Modules,
                    SharedPackageIds.Validations,
                    SharedPackageIds.Licensing,
                    SharedPackageIds.Interfaces,
                    SharedPackageIds.Enums,
                    SharedPackageIds.Extensions,
                    SharedPackageIds.Converters,
                    SharedPackageIds.Helpers,
                    SharedPackageIds.Https,
                    SharedPackageIds.Servers
                },

                AppPlatform.Custom => Array.Empty<string>(),

                _ => CreateDefaultPackages().Select(p => p.Id).ToArray()
            };
        }
    }
}
