// Thêm mới: Lớp vỏ phản hồi JSON chuẩn { success, message, data } nhận từ Contellation.API qua HttpConnect.
using System.Text.Json;

namespace Contellation.Mobile.Services
{
    /// <summary>
    /// Bao bọc phản hồi API chuẩn để giải mã phần <see cref="Data"/> thành DTO cụ thể theo chuẩn MapObjectToClass.
    /// </summary>
    public sealed class En_MobileApiEnvelope
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public JsonElement? Data { get; set; }
    }
}
