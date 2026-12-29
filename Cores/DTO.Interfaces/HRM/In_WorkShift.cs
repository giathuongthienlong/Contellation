// Thêm mới: Interface ca làm việc chi tiết ánh xạ [vw_WorkShiftDetail].
namespace DTO.Interfaces.HRM
{
    public interface In_WorkShift
    {
        string ShiftId { get; set; }
        string ShiftCode { get; set; }
        string ShiftName { get; set; }
        string ShiftTypeId { get; set; }
        string ShiftTypeName { get; set; }
        TimeSpan StartTime { get; set; }
        TimeSpan EndTime { get; set; }
        decimal StandardHours { get; set; }
        decimal WorkDayCredit { get; set; }
        int GraceLateMinutes { get; set; }
        int GraceEarlyMinutes { get; set; }
        bool IsOvernight { get; set; }
        decimal NightShiftBonusRate { get; set; }
        int SegmentCount { get; set; }
        string? SegmentTimes { get; set; }
        List<In_WorkShiftSegment> Segments { get; set; }
    }
}
