// Thêm mới: Interface khung giờ ca gãy ánh xạ bảng [WorkShiftSegment].
namespace DTO.Interfaces.HRM
{
    public interface In_WorkShiftSegment
    {
        int SegmentId { get; set; }
        string ShiftId { get; set; }
        byte SegmentOrder { get; set; }
        TimeSpan StartTime { get; set; }
        TimeSpan EndTime { get; set; }
        bool IsOvernight { get; set; }
    }
}
