// Thêm mới: Thực thể loại ca làm việc ánh xạ bảng [ShiftType].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("ShiftType", Schema = "dbo")]
    public sealed class En_ShiftType : In_ShiftType
    {
        [SqlKey]
        public string ShiftTypeId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? Description { get; set; }
        [SqlSoftDeleteColumn]
        public bool IsDeleted { get; set; }
    }
}
