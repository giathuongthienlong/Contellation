using BLL.Exceptions;
using BLL.Heplers;
using BLL.Interfaces;
using DAL.Interfaces;
using DTO.HRM;

namespace BLL.HRM
{
    // ========================== PHÂN HỆ 4: LƯƠNG VN & KPI ==========================
    public sealed class PayrollKpiService : In_PayrollKpiService
    {
        private readonly In_PayrollKpiRepository _repo;

        public PayrollKpiService(In_PayrollKpiRepository repo)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        }

        public Task<List<PayrollPeriodDto>> GetPeriodsAsync(CancellationToken ct = default) => _repo.GetPeriodsAsync(ct);

        public async Task CreatePeriodAsync(PayrollPeriodDto request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            if (request.ToDate.Date < request.FromDate.Date)
                throw new HrmBusinessException("Ngày kết thúc kỳ lương không được nhỏ hơn ngày bắt đầu.", 400, "INVALID_PERIOD_RANGE");
            await _repo.CreatePeriodAsync(request, ct).ConfigureAwait(false);
        }

        public async Task<List<EmployeeKpiDetailDto>> CalculateKpiAsync(CalculateKpiRequestDto request, string? calculatedBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            return await _repo.CalculateKpiFromTasksAsync(request.PeriodId, request.IdEmployee, calculatedBy, ct).ConfigureAwait(false);
        }

        public Task<List<EmployeeKpiDetailDto>> GetKpiDetailsAsync(string periodId, string? employeeId = null, CancellationToken ct = default)
            => _repo.GetKpiDetailsAsync(periodId, employeeId, ct);

        public async Task<List<PayrollSummaryDto>> CalculatePayrollAsync(CalculatePayrollRequestDto request, string? calculatedBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            return await _repo.CalculateVnPayrollAsync(request.PeriodId, request.IdEmployee, calculatedBy, ct).ConfigureAwait(false);
        }

        public Task<List<PayrollSummaryDto>> GetPayrollSummariesAsync(string periodId, string? employeeId = null, CancellationToken ct = default)
            => _repo.GetPayrollSummariesAsync(periodId, employeeId, ct);
    }
}
