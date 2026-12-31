// Thêm mới: Interface trừu tượng cho mọi bộ chuyển đổi máy chấm công (ZKTeco TCP 4370, nhập tệp CSV/TXT...).
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_AttendanceDeviceAdapter
    {
        /// <summary>Tên giao thức mà bộ chuyển đổi hỗ trợ (ví dụ: ZKTeco, FileImport).</summary>
        string Protocol { get; }

        /// <summary>Kiểm tra kết nối tới máy chấm công (TCP handshake + xác thực CommKey nếu có).</summary>
        Task<(bool Success, string Message)> TestConnectionAsync(In_AttendanceDevice device, CancellationToken ct = default);

        /// <summary>Kéo danh sách bản ghi quẹt chấm công từ thiết bị hoặc nội dung tệp.</summary>
        Task<List<In_DevicePunchRecord>> PullPunchesAsync(In_AttendanceDevice device, string? rawFileContent = null, CancellationToken ct = default);
    }
}
