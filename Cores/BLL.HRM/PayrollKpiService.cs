// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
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

        public Task<List<In_PayrollPeriod>> GetPeriodsAsync(CancellationToken ct = default) => _repo.GetPeriodsAsync(ct);

        public async Task CreatePeriodAsync(In_PayrollPeriod request, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            if (request.ToDate.Date < request.FromDate.Date)
                throw new HrmBusinessException("Ngày kết thúc kỳ lương không được nhỏ hơn ngày bắt đầu.", 400, "INVALID_PERIOD_RANGE");
            await _repo.CreatePeriodAsync(request, ct).ConfigureAwait(false);
        }

        public async Task<List<In_EmployeeKpiDetail>> CalculateKpiAsync(In_PeriodEmployeeRequest request, string? calculatedBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            // Thêm mới: Nếu chỉ định nhân viên cụ thể, chặn công ty mẹ tính KPI cho nhân viên thuộc công ty con (403).
            if (!string.IsNullOrWhiteSpace(request.IdEmployee))
            {
                string? companyId = await _repo.GetEmployeeCompanyIdAsync(request.IdEmployee.Trim(), ct).ConfigureAwait(false);
                HrmTenantGuard.EnsureWritable(companyId, $"Không tìm thấy nhân sự '{request.IdEmployee}'.", "EMPLOYEE_NOT_FOUND");
            }
            return await _repo.CalculateKpiFromTasksAsync(request.PeriodId, request.IdEmployee, calculatedBy, ct).ConfigureAwait(false);
        }

        public Task<List<In_EmployeeKpiDetail>> GetKpiDetailsAsync(string periodId, string? employeeId = null, CancellationToken ct = default)
            => _repo.GetKpiDetailsAsync(periodId, employeeId, ct);

        public async Task<List<In_PayrollSummary>> CalculatePayrollAsync(In_PeriodEmployeeRequest request, string? calculatedBy, CancellationToken ct = default)
        {
            HrmSecurityHelper.EnsureValid(request);
            // Thêm mới: Nếu chỉ định nhân viên cụ thể, chặn công ty mẹ tính lương cho nhân viên thuộc công ty con (403).
            if (!string.IsNullOrWhiteSpace(request.IdEmployee))
            {
                string? companyId = await _repo.GetEmployeeCompanyIdAsync(request.IdEmployee.Trim(), ct).ConfigureAwait(false);
                HrmTenantGuard.EnsureWritable(companyId, $"Không tìm thấy nhân sự '{request.IdEmployee}'.", "EMPLOYEE_NOT_FOUND");
            }
            return await _repo.CalculateVnPayrollAsync(request.PeriodId, request.IdEmployee, calculatedBy, ct).ConfigureAwait(false);
        }

        public Task<List<In_PayrollSummary>> GetPayrollSummariesAsync(string periodId, string? employeeId = null, CancellationToken ct = default)
            => _repo.GetPayrollSummariesAsync(periodId, employeeId, ct);
    }
}
