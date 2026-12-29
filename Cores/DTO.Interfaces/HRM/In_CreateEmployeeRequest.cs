// Thêm mới: Interface tạo mới nhân sự kế thừa In_UpdateEmployeeRequest (không lặp trường).
namespace DTO.Interfaces.HRM
{
    public interface In_CreateEmployeeRequest : In_UpdateEmployeeRequest
    {
        string Id { get; set; }
        DateTime? HireDate { get; set; }
        bool IsDeleted { get; set; }
    }
}
