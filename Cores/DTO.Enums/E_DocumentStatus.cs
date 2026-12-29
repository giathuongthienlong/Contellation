// Thêm mới: Enum trạng thái giấy tờ hẹn nộp của nhân sự (A6).
namespace DTO.Enums
{
    public enum E_DocumentStatus
    {
        Pending = 0,
        Submitted = 1,
        Verified = 2,
        Overdue = 3,
        Waived = 4
    }
}
