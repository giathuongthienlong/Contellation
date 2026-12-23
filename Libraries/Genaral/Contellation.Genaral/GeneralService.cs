// Thay đổi: Bọc đăng ký DI theo symbol CONTELLATION_MODULE_* để hồ sơ Mobile/Minimal (tắt Helpers/Servers) vẫn biên dịch được.
using Microsoft.Extensions.DependencyInjection;

#if CONTELLATION_MODULE_HTTPS
using Contellation.Genaral.Https;
using Contellation.General.Interfaces.Https;
#endif

#if CONTELLATION_MODULE_QRCODER
using Contellation.Genaral.QRCoder;
using Contellation.General.Interfaces.QRCoder;
#endif

#if CONTELLATION_MODULE_SERVERS
using Contellation.Genaral.Servers;
using Contellation.General;
#endif

#if CONTELLATION_MODULE_HELPERS
using Contellation.Genaral.Heplers;
using Contellation.General.Interfaces.Config;
#endif

namespace Contellation.Genaral
{
    /// <summary>
    /// Đăng ký các dịch vụ Contellation.Genaral vào <see cref="IServiceCollection"/> (chỉ các module đang được biên dịch).
    /// </summary>
    public static class GeneralService
    {
        /// <summary>
        /// Thêm các dịch vụ Genaral đã bật (Https / QRCoder / Servers / Helpers) vào <paramref name="services"/>.
        /// </summary>
        public static void ConfigureServices(this IServiceCollection services)
        {
#if CONTELLATION_MODULE_SERVERS
            services.AddSingleton<In_Connect, Connect>();
#endif
#if CONTELLATION_MODULE_HTTPS
            services.AddSingleton<In_HttpConnect, HttpConnect>();
#endif
#if CONTELLATION_MODULE_QRCODER
            services.AddSingleton<In_QRCode, QRCodeService>();
#endif
#if CONTELLATION_MODULE_HELPERS
            services.AddSingleton<In_XML, XML>();
#endif
        }
    }
}
