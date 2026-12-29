// Thêm mới: Interface phân ca nhân sự ánh xạ bảng [EmployeeShiftSchedule].
namespace DTO.Interfaces.HRM
{
    public interface In_EmployeeShiftSchedule
    {
        long ScheduleId { get; set; }
        string IdEmployee { get; set; }
        string ShiftId { get; set; }
        DateTime WorkDate { get; set; }
        bool IsDayOff { get; set; }
        string? Note { get; set; }
    }
}
