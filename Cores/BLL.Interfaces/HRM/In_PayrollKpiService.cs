using DTO.HRM;

namespace BLL.Interfaces
{
    public interface In_PayrollKpiService
    {
        Task<List<PayrollPeriodDto>> GetPeriodsAsync(CancellationToken ct = default);
        Task CreatePeriodAsync(PayrollPeriodDto request, CancellationToken ct = default);
        Task<List<EmployeeKpiDetailDto>> CalculateKpiAsync(CalculateKpiRequestDto request, string? calculatedBy, CancellationToken ct = default);
        Task<List<EmployeeKpiDetailDto>> GetKpiDetailsAsync(string periodId, string? employeeId = null, CancellationToken ct = default);
        Task<List<PayrollSummaryDto>> CalculatePayrollAsync(CalculatePayrollRequestDto request, string? calculatedBy, CancellationToken ct = default);
        Task<List<PayrollSummaryDto>> GetPayrollSummariesAsync(string periodId, string? employeeId = null, CancellationToken ct = default);
    }
}
