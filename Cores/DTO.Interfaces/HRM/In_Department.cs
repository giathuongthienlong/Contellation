// Thêm mới: Interface phòng ban ánh xạ bảng [Department].
namespace DTO.Interfaces.HRM
{
    public interface In_Department
    {
        string Id { get; set; }
        string? DepartmentCode { get; set; }
        string DisplayName { get; set; }
        string? ParentDepartmentId { get; set; }
        byte HierarchyLevel { get; set; }
        string? ManagerEmployeeId { get; set; }
    }
}
