// Thêm mới: Interface giấy tờ hẹn nộp của nhân sự và cảnh báo quá hạn (A6).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeRequiredDocument : In_TenantEntity<int>
    {
        string IdEmployee { get; set; }
        string DocumentType { get; set; }
        string DocumentName { get; set; }
        bool IsMandatory { get; set; }
        DateTime DueDate { get; set; }
        DateTime? SubmittedDate { get; set; }
        string Status { get; set; }
        string? FileUrl { get; set; }
        string? VerifiedBy { get; set; }
        string? Note { get; set; }
    }
}
