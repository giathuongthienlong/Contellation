// Thêm mới: Interface kỳ lương ánh xạ bảng [PayrollPeriod].
namespace DTO.Interfaces.HRM
{
    public interface In_PayrollPeriod
    {
        string PeriodId { get; set; }
        short YearNum { get; set; }
        byte MonthNum { get; set; }
        DateTime FromDate { get; set; }
        DateTime ToDate { get; set; }
        decimal StandardWorkDays { get; set; }
        string Status { get; set; }
    }
}
