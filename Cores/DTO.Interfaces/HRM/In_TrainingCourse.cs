// Thêm mới: Interface khóa đào tạo nội bộ.
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_TrainingCourse : In_TenantEntity<string>
    {
        string CourseCode { get; set; }
        string DisplayName { get; set; }
        string? Trainer { get; set; }
        DateTime StartDate { get; set; }
        DateTime? EndDate { get; set; }
        string Status { get; set; }
    }
}
