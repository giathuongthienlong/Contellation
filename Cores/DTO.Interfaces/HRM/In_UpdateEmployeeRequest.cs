// Thêm mới: Interface cập nhật nhân sự kế thừa In_EmployeeCore (tách từ EmployeeDtos.cs).
namespace DTO.Interfaces.HRM
{
    public interface In_UpdateEmployeeRequest : In_EmployeeCore
    {
        string? UpdateBy { get; set; }
        DateTime? UpdateTime { get; set; }
    }
}
