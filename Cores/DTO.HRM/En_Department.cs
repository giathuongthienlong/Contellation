// Thêm mới: Thực thể phòng ban ánh xạ bảng [Department].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("Department", Schema = "dbo")]
    public sealed class En_Department : In_Department
    {
        [SqlKey]
        public string Id { get; set; } = string.Empty;
        public string? DepartmentCode { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public string? ParentDepartmentId { get; set; }
        public byte HierarchyLevel { get; set; }
        public string? ManagerEmployeeId { get; set; }
        [SqlSoftDeleteColumn]
        public bool IsDeleted { get; set; }
    }
}
