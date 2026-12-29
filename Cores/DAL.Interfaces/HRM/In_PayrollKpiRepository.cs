using DTO.HRM;

namespace DAL.Interfaces
{
    public interface In_PayrollKpiRepository
    {
        Task<List<PayrollPeriodDto>> GetPeriodsAsync(CancellationToken ct = default);
        Task CreatePeriodAsync(PayrollPeriodDto request, CancellationToken ct = default);
        Task<List<EmployeeKpiDetailDto>> CalculateKpiFromTasksAsync(string periodId, string? employeeId, string? calculatedBy, CancellationToken ct = default);
        Task<List<EmployeeKpiDetailDto>> GetKpiDetailsAsync(string periodId, string? employeeId = null, CancellationToken ct = default);
        Task<List<PayrollSummaryDto>> CalculateVnPayrollAsync(string periodId, string? employeeId, string? calculatedBy, CancellationToken ct = default);
        Task<List<PayrollSummaryDto>> GetPayrollSummariesAsync(string periodId, string? employeeId = null, CancellationToken ct = default);
    }
}
