// Thêm mới: Interface tin tuyển dụng cơ bản.
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_JobPosting : In_TenantEntity<string>
    {
        string? IdDepartment { get; set; }
        string? IdPosition { get; set; }
        string Title { get; set; }
        int Headcount { get; set; }
        string Status { get; set; }
        DateTime OpenDate { get; set; }
        DateTime? CloseDate { get; set; }
    }
}
