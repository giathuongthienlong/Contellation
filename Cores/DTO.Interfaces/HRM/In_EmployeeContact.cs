// Thêm mới: Interface thông tin liên hệ nhân sự ánh xạ bảng [EmployeeContact].
namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeContact
    {
        int ContactId { get; set; }
        string IdEmployee { get; set; }
        string? PersonalPhone { get; set; }
        string? WorkPhone { get; set; }
        string? PersonalEmail { get; set; }
        string? WorkEmail { get; set; }
        string? EmergencyContactName { get; set; }
        string? EmergencyRelationship { get; set; }
        string? EmergencyPhone { get; set; }
        bool IsPrimary { get; set; }
    }
}
