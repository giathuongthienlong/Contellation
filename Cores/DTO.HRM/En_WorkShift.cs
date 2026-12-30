// Thêm mới: Thực thể ca làm việc ánh xạ [vw_WorkShiftDetail].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("WorkShift", Schema = "dbo", ViewName = "vw_WorkShiftDetail")]
    public sealed class En_WorkShift : In_WorkShift
    {
        [SqlKey]
        public string ShiftId { get; set; } = string.Empty;
        public string ShiftCode { get; set; } = string.Empty;
        // Sửa: View dùng tên ShiftName, còn bảng gốc dùng tên cột DisplayName.
        [SqlColumn("ShiftName", TableName = "DisplayName")]
        public string ShiftName { get; set; } = string.Empty;
        public string ShiftTypeId { get; set; } = string.Empty;
        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.
        [SqlColumn("ShiftTypeName", ReadOnly = true, ViewOnly = true)]
        public string ShiftTypeName { get; set; } = string.Empty;
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public decimal StandardHours { get; set; }
        public decimal WorkDayCredit { get; set; }
        public int GraceLateMinutes { get; set; }
        public int GraceEarlyMinutes { get; set; }
        public bool IsOvernight { get; set; }
        public decimal NightShiftBonusRate { get; set; }
        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.
        [SqlColumn("SegmentCount", ReadOnly = true, ViewOnly = true)]
        public int SegmentCount { get; set; }
        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.
        [SqlColumn("SegmentTimes", ReadOnly = true, ViewOnly = true)]
        public string? SegmentTimes { get; set; }
        [SqlIgnore]
        public List<In_WorkShiftSegment> Segments { get; set; } = new();
    }
}
