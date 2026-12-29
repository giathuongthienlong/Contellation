// Thêm mới: Interface bằng chứng đính kèm cho bản ghi vi phạm (A1).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeViolationEvidence : In_TenantEntity<int>
    {
        int ViolationId { get; set; }
        string FileName { get; set; }
        string FileUrl { get; set; }
        string? FileType { get; set; }
        string? Description { get; set; }
        string? UploadedBy { get; set; }
    }
}
