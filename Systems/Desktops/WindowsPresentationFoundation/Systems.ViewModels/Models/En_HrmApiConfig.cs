// Thêm mới: Thực thể cấu hình địa chỉ gốc Contellation.API cho ứng dụng WPF, đọc từ appsettings.json.
using System.IO;
using System.Text.Json;
using Systems.Interfaces;

namespace Systems.ViewModels.Models
{
    /// <summary>
    /// Cấu hình kết nối tới máy chủ Contellation.API.
    /// </summary>
    public sealed class En_HrmApiConfig : In_HrmApiConfig
    {
        /// <summary>Địa chỉ gốc mặc định khớp với launchSettings.json của Contellation.API.</summary>
        public string BaseUrl { get; set; } = "http://localhost:5108";

        /// <summary>Thời gian chờ HTTP mặc định (giây).</summary>
        public int TimeoutSeconds { get; set; } = 30;

        /// <summary>
        /// Đọc cấu hình từ tệp appsettings.json cạnh tệp thực thi; nếu thiếu tệp thì dùng giá trị mặc định.
        /// </summary>
        public static In_HrmApiConfig LoadFromAppDirectory(string? baseDirectory = null)
        {
            var config = new En_HrmApiConfig();
            try
            {
                string dir = string.IsNullOrWhiteSpace(baseDirectory) ? AppContext.BaseDirectory : baseDirectory;
                string path = Path.Combine(dir, "appsettings.json");
                if (!File.Exists(path))
                    return config;

                using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
                if (doc.RootElement.TryGetProperty("HrmApi", out JsonElement section))
                {
                    if (section.TryGetProperty("BaseUrl", out JsonElement urlElem) && urlElem.ValueKind == JsonValueKind.String)
                    {
                        string? url = urlElem.GetString();
                        if (!string.IsNullOrWhiteSpace(url))
                            config.BaseUrl = url.Trim().TrimEnd('/');
                    }

                    if (section.TryGetProperty("TimeoutSeconds", out JsonElement timeoutElem) && timeoutElem.TryGetInt32(out int seconds) && seconds > 0)
                        config.TimeoutSeconds = seconds;
                }
            }
            catch
            {
                // Giữ cấu hình mặc định nếu appsettings.json sai định dạng để ứng dụng vẫn khởi chạy được.
            }

            return config;
        }
    }
}
