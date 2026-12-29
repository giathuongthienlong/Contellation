// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
using DTO.HRM;

namespace BLL.Interfaces
{
    public interface In_PayrollKpiService
    {
        Task<List<In_PayrollPeriod>> GetPeriodsAsync(CancellationToken ct = default);
        Task CreatePeriodAsync(In_PayrollPeriod request, CancellationToken ct = default);
        Task<List<In_EmployeeKpiDetail>> CalculateKpiAsync(In_PeriodEmployeeRequest request, string? calculatedBy, CancellationToken ct = default);
        Task<List<In_EmployeeKpiDetail>> GetKpiDetailsAsync(string periodId, string? employeeId = null, CancellationToken ct = default);
        Task<List<In_PayrollSummary>> CalculatePayrollAsync(In_PeriodEmployeeRequest request, string? calculatedBy, CancellationToken ct = default);
        Task<List<In_PayrollSummary>> GetPayrollSummariesAsync(string periodId, string? employeeId = null, CancellationToken ct = default);
    }
}
