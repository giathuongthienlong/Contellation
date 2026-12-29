// Thêm mới: Thực thể khung giờ ca gãy ánh xạ bảng [WorkShiftSegment].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("WorkShiftSegment", Schema = "dbo")]
    public sealed class En_WorkShiftSegment : In_WorkShiftSegment
    {
        [SqlKey]
        [SqlIdentity]
        public int SegmentId { get; set; }
        public string ShiftId { get; set; } = string.Empty;
        public byte SegmentOrder { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public bool IsOvernight { get; set; }
    }
}
