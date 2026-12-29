// Thêm mới: Interface loại ca làm việc ánh xạ bảng [ShiftType].
namespace DTO.Interfaces.HRM
{
    public interface In_ShiftType
    {
        string ShiftTypeId { get; set; }
        string DisplayName { get; set; }
        string? Description { get; set; }
    }
}
