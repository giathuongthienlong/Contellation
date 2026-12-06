using Microsoft.Maui.Hosting;

namespace Contellation.Icons
{
    public static class IconsMauiAppBuilderExtensions
    {
        /// <summary>
        /// Đăng ký các font biểu tượng của Contellation (nhúng trong assembly) vào ứng dụng MAUI.
        /// Gọi trong <c>MauiProgram.CreateMauiApp()</c>: <c>builder.UseContellationIcons();</c>.
        /// Không truyền tham số = đăng ký cả 6 bộ; truyền <paramref name="sets"/> để chỉ đăng ký các bộ cần dùng.
        /// </summary>
        public static MauiAppBuilder UseContellationIcons(this MauiAppBuilder builder, params IconSet[] sets)
        {
            var assembly = typeof(IconsMauiAppBuilderExtensions).Assembly;
            builder.ConfigureFonts(fonts =>
            {
                foreach (var info in IconFontInfo.All)
                {
                    if (sets.Length == 0 || Array.IndexOf(sets, info.Set) >= 0)
                    {
                        fonts.AddEmbeddedResourceFont(assembly, info.FileName, info.Alias);
                    }
                }
            });

            return builder;
        }
    }
}
