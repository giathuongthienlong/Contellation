// Thay đổi: Chuyển toàn bộ PayrollKpiRepository sang sử dụng bộ sinh truy vấn tự động và ExecuteStoredProcedureAsync của In_SqlExecute (không viết tay SQL).
using Contellation.Genaral.Heplers;
using Contellation.General.Interfaces.Server;
using DAL.Interfaces;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class PayrollKpiRepository : In_PayrollKpiRepository
    {
        private readonly In_HrmDbContext _db;

        public PayrollKpiRepository(In_HrmDbContext db)
        {
            _db = db;
        }

        public Task<List<In_PayrollPeriod>> GetPeriodsAsync(CancellationToken ct = default)
            => _db.HrmDb.SelectAsync<In_PayrollPeriod, En_PayrollPeriod>(
                new SqlQueryFilter { OrderBy = nameof(En_PayrollPeriod.PeriodId), OrderDescending = true }, ct);

        public Task CreatePeriodAsync(In_PayrollPeriod request, CancellationToken ct = default)
        {
            En_PayrollPeriod entity = request is En_PayrollPeriod c ? c : ObjectMapper.MapObjectToClass<En_PayrollPeriod>(request);
            return _db.HrmDb.InsertAsync(entity, ct);
        }

        public async Task<List<In_EmployeeKpiDetail>> CalculateKpiFromTasksAsync(string periodId, string? employeeId, string? calculatedBy, CancellationToken ct = default)
        {
            // Gọi Stored Procedure tính KPI qua bộ sinh lời gọi SP tham số hóa của In_SqlExecute.
            await _db.HrmDb.ExecuteStoredProcedureNonQueryAsync(
                "sp_CalculateEmployeeKpiFromTasks",
                // Sửa: Truyền phạm vi công ty được ghi để SP không tính KPI cho nhân viên công ty khác.
                new { PeriodId = periodId, IdEmployee = employeeId, CalculatedBy = calculatedBy, CompanyIds = SqlTenantScopeAccessor.Current is { } scope ? string.Join(",", scope.WriteCompanyIds) : null },
                ct: ct).ConfigureAwait(false);
            return await GetKpiDetailsAsync(periodId, employeeId, ct).ConfigureAwait(false);
        }

        public Task<List<In_EmployeeKpiDetail>> GetKpiDetailsAsync(string periodId, string? employeeId = null, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { UseView = true, OrderBy = nameof(En_EmployeeKpiDetail.KpiScore10), OrderDescending = true };
            filter.Equals[nameof(En_EmployeeKpiDetail.PeriodId)] = periodId;
            if (!string.IsNullOrWhiteSpace(employeeId))
                filter.Equals[nameof(En_EmployeeKpiDetail.IdEmployee)] = employeeId.Trim();
            return _db.HrmDb.SelectAsync<In_EmployeeKpiDetail, En_EmployeeKpiDetail>(filter, ct);
        }

        public async Task<List<In_PayrollSummary>> CalculateVnPayrollAsync(string periodId, string? employeeId, string? calculatedBy, CancellationToken ct = default)
        {
            // Gọi Stored Procedure tính lương VN qua bộ sinh lời gọi SP tham số hóa của In_SqlExecute.
            await _db.HrmDb.ExecuteStoredProcedureNonQueryAsync(
                "sp_CalculateVnPayroll",
                // Sửa: Truyền phạm vi công ty được ghi để SP không tính lương cho nhân viên công ty khác.
                new { PeriodId = periodId, IdEmployee = employeeId, CalculatedBy = calculatedBy, CompanyIds = SqlTenantScopeAccessor.Current is { } scope ? string.Join(",", scope.WriteCompanyIds) : null },
                ct: ct).ConfigureAwait(false);
            return await GetPayrollSummariesAsync(periodId, employeeId, ct).ConfigureAwait(false);
        }

        public Task<List<In_PayrollSummary>> GetPayrollSummariesAsync(string periodId, string? employeeId = null, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter { UseView = true, OrderBy = nameof(En_PayrollSummary.IdEmployee) };
            filter.Equals[nameof(En_PayrollSummary.PeriodId)] = periodId;
            if (!string.IsNullOrWhiteSpace(employeeId))
                filter.Equals[nameof(En_PayrollSummary.IdEmployee)] = employeeId.Trim();
            return _db.HrmDb.SelectAsync<In_PayrollSummary, En_PayrollSummary>(filter, ct);
        }

        // Thêm mới: Đọc CompanyId của nhân viên trong phạm vi đọc của request để chặn tính lương / KPI cho nhân sự công ty con.
        public async Task<string?> GetEmployeeCompanyIdAsync(string employeeId, CancellationToken ct = default)
        {
            En_EmployeeProfile? emp = await _db.HrmDb.SelectByIdAsync<En_EmployeeProfile>(employeeId, useView: true, ct: ct).ConfigureAwait(false);
            return emp?.CompanyId;
        }
    }
}
