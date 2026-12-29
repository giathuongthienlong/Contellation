// Thêm mới: Interface hồ sơ nhân sự tổng hợp kế thừa In_EmployeeCore ánh xạ từ [vw_EmployeeProfile].
namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeProfile : In_EmployeeCore
    {
        string IdEmployee { get; set; }
        Guid? UserId { get; set; }
        DateTime? HireDate { get; set; }
        string? DepartmentName { get; set; }
        string? PositionName { get; set; }
        string? JobTitle { get; set; }
        byte? PositionLevel { get; set; }
        string? LevelSalaryName { get; set; }
        string? DirectManagerName { get; set; }
        string? PersonalPhone { get; set; }
        string? WorkPhone { get; set; }
        string? PersonalEmail { get; set; }
        string? WorkEmail { get; set; }
        string? PrimaryAddressType { get; set; }
        string? PrimaryAddress { get; set; }
    }
}
