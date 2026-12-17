using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Windows.Media.Imaging;

namespace Contellation.Custom.Controls.Gravatars
{
    // Thêm mới (yêu cầu "Gravatars dễ dùng hơn": tải ảnh Gravatar thật theo Email, không chặn UI, có bộ nhớ đệm, không thư viện ngoài).
    //  - Chỉ dùng thư viện có sẵn của .NET: HttpClient, SHA256, BitmapImage.
    //  - Tải + giải mã ảnh ở luồng nền; ảnh được Freeze nên gán sang luồng UI an toàn.
    //  - Bộ nhớ đệm theo URL dùng chung cho mọi ui:Gravatar: 50 avatar cùng email trong danh sách chỉ tải 1 lần, kể cả khi đang tải dở
    //    (lưu Task chứ không lưu kết quả). Email không có Gravatar (HTTP 404) cũng được nhớ để không hỏi lại.
    //  - Lỗi mạng KHÔNG được nhớ → lần sau thử lại.
    /// <summary>Tải và lưu đệm ảnh từ gravatar.com (dùng nội bộ bởi <see cref="Gravatar"/>).</summary>
    public static class GravatarImageCache
    {
        // Một HttpClient dùng chung cho cả ứng dụng (khuyến nghị của .NET: tạo mới mỗi lần sẽ cạn socket).
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): Http → _http, Cache → _cache. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

        private static readonly ConcurrentDictionary<string, Task<ImageSource?>> _cache = new ConcurrentDictionary<string, Task<ImageSource?>>();

        /// <summary>Số mục tối đa trong bộ nhớ đệm; vượt quá thì xoá hết (đơn giản, tránh đệm phình mãi trong ứng dụng chạy lâu).</summary>
        public static int MaxEntries { get; set; } = 512;

        /// <summary>Địa chỉ máy chủ ảnh (đổi được nếu dùng máy chủ tương thích Gravatar, ví dụ Libravatar hoặc proxy nội bộ).</summary>
        public static string BaseUrl { get; set; } = "https://gravatar.com/avatar/";

        /// <summary>Mã băm SHA-256 (chữ thường) của email đã chuẩn hoá (cắt khoảng trắng, chữ thường) theo quy định của Gravatar.</summary>
        public static string HashEmail(string email)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(email.Trim().ToLowerInvariant()))).ToLowerInvariant();

        /// <summary>Tạo URL ảnh: d=404 để email không có Gravatar trả về 404 (khi đó control hiện nội dung thay thế của chính nó).</summary>
        public static string BuildUrl(string email, int pixelSize, string rating)
            => $"{BaseUrl}{HashEmail(email)}?s={pixelSize}&d=404&r={Uri.EscapeDataString(string.IsNullOrWhiteSpace(rating) ? "g" : rating)}";

        /// <summary>Lấy ảnh (từ đệm hoặc tải mới). Trả về null nếu email không có Gravatar hoặc tải lỗi.</summary>
        public static Task<ImageSource?> GetAsync(string url, int decodePixelSize)
        {
            if (_cache.Count > MaxEntries) _cache.Clear();
            var task = _cache.GetOrAdd(url, u => Task.Run(() => DownloadAsync(u, decodePixelSize)));
            return task;
        }

        /// <summary>Xoá bộ nhớ đệm (ví dụ sau khi người dùng đổi ảnh Gravatar).</summary>
        public static void Clear() => _cache.Clear();

        private static async Task<ImageSource?> DownloadAsync(string url, int decodePixelSize)
        {
            try
            {
                using var response = await _http.GetAsync(url).ConfigureAwait(false);
                // 404 = email không có Gravatar → nhớ kết quả null (không hỏi lại).
                if (response.StatusCode == HttpStatusCode.NotFound) return null;
                if (!response.IsSuccessStatusCode) { _cache.TryRemove(url, out _); return null; }

                var bytes = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                // OnLoad: đọc hết vào bộ nhớ ngay để đóng được stream; DecodePixelWidth: giải mã đúng cỡ cần dùng, đỡ tốn RAM.
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = decodePixelSize;
                bitmap.StreamSource = new MemoryStream(bytes);
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch
            {
                // Mất mạng/hết thời gian/ảnh hỏng: không nhớ lỗi để lần sau thử lại; control giữ nội dung thay thế.
                _cache.TryRemove(url, out _);
                return null;
            }
        }
    }
}
