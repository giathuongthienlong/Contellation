// Thêm mới: Interface quan hệ gia đình & người phụ thuộc của nhân sự (A6).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeFamily : In_TenantEntity<int>
    {
        string IdEmployee { get; set; }
        string FullName { get; set; }
        string Relationship { get; set; }
        DateTime? DateOfBirth { get; set; }
        string? Phone { get; set; }
        string? CitizenId { get; set; }
        string? Occupation { get; set; }
        bool IsDependent { get; set; }
        bool IsEmergencyContact { get; set; }
        string? Address { get; set; }
    }
}
