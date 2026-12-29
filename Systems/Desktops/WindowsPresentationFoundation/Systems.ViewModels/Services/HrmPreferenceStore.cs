// Thêm mới: Lưu và đọc tùy chọn không nhạy cảm (Ghi nhớ tên đăng nhập, công ty/phân hệ, theme) vào thư mục LocalApplicationData.
using System.IO;
using System.Text.Json;
using Systems.ViewModels.Models;

namespace Systems.ViewModels.Services
{
    /// <summary>
    /// Quản lý tệp tùy chọn cục bộ của ứng dụng WPF (tuyệt đối không lưu mật khẩu hay JWT ra đĩa).
    /// </summary>
    public static class HrmPreferenceStore
    {
        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        private static string GetFilePath()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root))
                root = Path.GetTempPath();

            return Path.Combine(root, "Contellation", "hrm-desktop-prefs.json");
        }

        /// <summary>Đọc tùy chọn đã lưu; trả mặc định nếu chưa có tệp.</summary>
        public static En_LoginPreference Load()
        {
            try
            {
                string path = GetFilePath();
                if (!File.Exists(path))
                    return new En_LoginPreference();

                return JsonSerializer.Deserialize<En_LoginPreference>(File.ReadAllText(path), _jsonOptions)
                       ?? new En_LoginPreference();
            }
            catch
            {
                return new En_LoginPreference();
            }
        }

        /// <summary>Lưu tùy chọn hiện tại xuống đĩa.</summary>
        public static void Save(En_LoginPreference preference)
        {
            try
            {
                string path = GetFilePath();
                string? dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrWhiteSpace(dir))
                    Directory.CreateDirectory(dir);

                File.WriteAllText(path, JsonSerializer.Serialize(preference, _jsonOptions));
            }
            catch
            {
                // Bỏ qua lỗi ghi tệp cấu hình cục bộ để không cản trở luồng đăng nhập.
            }
        }
    }
}
