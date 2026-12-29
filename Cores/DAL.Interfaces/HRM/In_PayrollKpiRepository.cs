// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
using DTO.HRM;

namespace DAL.Interfaces
{
    public interface In_PayrollKpiRepository
    {
        Task<List<In_PayrollPeriod>> GetPeriodsAsync(CancellationToken ct = default);
        Task CreatePeriodAsync(In_PayrollPeriod request, CancellationToken ct = default);
        Task<List<In_EmployeeKpiDetail>> CalculateKpiFromTasksAsync(string periodId, string? employeeId, string? calculatedBy, CancellationToken ct = default);
        Task<List<In_EmployeeKpiDetail>> GetKpiDetailsAsync(string periodId, string? employeeId = null, CancellationToken ct = default);
        Task<List<In_PayrollSummary>> CalculateVnPayrollAsync(string periodId, string? employeeId, string? calculatedBy, CancellationToken ct = default);
        Task<List<In_PayrollSummary>> GetPayrollSummariesAsync(string periodId, string? employeeId = null, CancellationToken ct = default);
    }
}
