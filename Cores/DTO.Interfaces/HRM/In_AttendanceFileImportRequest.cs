// Thêm mới: Interface DTO yêu cầu nhập nhật ký chấm công từ tệp CSV/TXT xuất từ máy chấm công.
namespace DTO.Interfaces.HRM
{
    public interface In_AttendanceFileImportRequest
    {
        string? DeviceId { get; set; }
        string FileName { get; set; }
        string FileContent { get; set; }
    }
}
