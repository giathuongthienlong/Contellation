// Thêm mới: Enum phân loại toàn bộ các loại đơn từ chấm công mở rộng (A2).
namespace DTO.Enums
{
    public enum E_AttendanceRequestType
    {
        LATE_ARRIVAL = 1,
        EARLY_LEAVE = 2,
        ONLINE_WFH = 3,
        BUSINESS_TRIP = 4,
        ATTENDANCE_CONFIRM = 5,
        ROTATIONAL_LEAVE = 6,
        RESIGNATION = 7,
        WORK_SUSPENSION = 8,
        LEAVE = 9,
        OVERTIME = 10
    }
}
