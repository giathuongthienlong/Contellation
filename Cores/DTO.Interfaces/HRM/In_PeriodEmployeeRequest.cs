// Thêm mới: Interface nền tảng cho yêu cầu tính KPI và tính lương theo kỳ/nhân viên (không lặp trường).
namespace DTO.Interfaces.HRM
{
    public interface In_PeriodEmployeeRequest
    {
        string PeriodId { get; set; }
        string? IdEmployee { get; set; }
    }
}
