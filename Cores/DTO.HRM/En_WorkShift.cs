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
        public string ShiftName { get; set; } = string.Empty;
        public string ShiftTypeId { get; set; } = string.Empty;
        [SqlColumn("ShiftTypeName", ReadOnly = true)]
        public string ShiftTypeName { get; set; } = string.Empty;
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public decimal StandardHours { get; set; }
        public decimal WorkDayCredit { get; set; }
        public int GraceLateMinutes { get; set; }
        public int GraceEarlyMinutes { get; set; }
        public bool IsOvernight { get; set; }
        public decimal NightShiftBonusRate { get; set; }
        [SqlColumn("SegmentCount", ReadOnly = true)]
        public int SegmentCount { get; set; }
        [SqlColumn("SegmentTimes", ReadOnly = true)]
        public string? SegmentTimes { get; set; }
        [SqlIgnore]
        public List<In_WorkShiftSegment> Segments { get; set; } = new();
    }
}
