// Thêm mới: Enum trạng thái kỳ công (mở / khóa / đóng) phục vụ chặn ghi khi kỳ công đã khóa (A3).
namespace DTO.Enums
{
    public enum E_AttendancePeriodStatus
    {
        Open = 0,
        Locked = 1,
        Closed = 2
    }
}
