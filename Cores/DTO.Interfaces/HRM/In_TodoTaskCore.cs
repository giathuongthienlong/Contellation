// Thêm mới: Interface thông tin cốt lõi công việc TodoTask (lớp nền không trùng lặp thuộc tính).
namespace DTO.Interfaces.HRM
{
    public interface In_TodoTaskCore
    {
        string TaskCode { get; set; }
        string Title { get; set; }
        string? Description { get; set; }
        Guid? ParentTaskId { get; set; }
        string AssignedByEmployeeId { get; set; }
        string? AssignedToEmployeeId { get; set; }
        string? AssignedDepartmentId { get; set; }
        byte HierarchyLevel { get; set; }
        byte Priority { get; set; }
        decimal Weight { get; set; }
        DateTime? StartDate { get; set; }
        DateTime? DueDate { get; set; }
    }
}
