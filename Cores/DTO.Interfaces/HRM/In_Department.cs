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

        // Thêm mới: Trả mã công ty qua interface để sơ đồ tổ chức và xuất CSV xác định đúng công ty của bản ghi.
        /// <summary>
        /// Mã công ty mà bản ghi thuộc về.
        /// </summary>
        string CompanyId { get; }
    }
}
