// Thêm mới: Thực thể chức vụ ánh xạ bảng [CompanyPosition].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("CompanyPosition", Schema = "dbo")]
    public sealed class En_CompanyPosition : In_CompanyPosition
    {
        [SqlKey]
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? JobTitle { get; set; }
        public byte HierarchyLevel { get; set; }
        public string? ParentPositionId { get; set; }
        [SqlSoftDeleteColumn]
        public bool IsDeleted { get; set; }
    }
}
