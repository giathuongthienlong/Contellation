// Thêm mới: Giao diện cấu hình kết nối HTTP tới Contellation.API cho ứng dụng WPF.
namespace Systems.Interfaces
{
    /// <summary>
    /// Hợp đồng cấu hình địa chỉ gốc và thời gian chờ khi gọi API HRM.
    /// </summary>
    public interface In_HrmApiConfig
    {
        /// <summary>Địa chỉ gốc của Contellation.API (ví dụ http://localhost:5108).</summary>
        string BaseUrl { get; set; }

        /// <summary>Thời gian chờ tối đa (giây) cho mỗi yêu cầu HTTP.</summary>
        int TimeoutSeconds { get; set; }
    }
}
