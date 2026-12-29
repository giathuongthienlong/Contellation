using DAL.AccessWrappers;
using DAL.Interfaces;
using DTO.HRM;
using System.Data;

namespace DAL.HRM
{
    // ========================== PHÂN HỆ 4: LƯƠNG VN & KPI ==========================
    public sealed class PayrollKpiRepository : In_PayrollKpiRepository
    {
        private readonly In_HrmDbContext _db;

        public PayrollKpiRepository(In_HrmDbContext db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public async Task<List<PayrollPeriodDto>> GetPeriodsAsync(CancellationToken ct = default)
        {
            const string sql = "SELECT [PeriodId], [YearNum], [MonthNum], [FromDate], [ToDate], [StandardWorkDays], [Status] FROM [dbo].[PayrollPeriod] ORDER BY [YearNum] DESC, [MonthNum] DESC;";
            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, null, ct).ConfigureAwait(false);
            List<PayrollPeriodDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new PayrollPeriodDto
                {
                    PeriodId = HrmDataMapper.GetString(r, "PeriodId"),
                    YearNum = HrmDataMapper.GetShort(r, "YearNum"),
                    MonthNum = HrmDataMapper.GetByte(r, "MonthNum"),
                    FromDate = HrmDataMapper.GetDateTime(r, "FromDate"),
                    ToDate = HrmDataMapper.GetDateTime(r, "ToDate"),
                    StandardWorkDays = HrmDataMapper.GetDecimal(r, "StandardWorkDays"),
                    Status = HrmDataMapper.GetString(r, "Status")
                });
            }
            return list;
        }

        public async Task CreatePeriodAsync(PayrollPeriodDto request, CancellationToken ct = default)
        {
            const string sql = @"
INSERT INTO [dbo].[PayrollPeriod] ([PeriodId], [YearNum], [MonthNum], [FromDate], [ToDate], [StandardWorkDays], [Status])
VALUES (@PeriodId, @YearNum, @MonthNum, @FromDate, @ToDate, @StandardWorkDays, 'Draft');";

            await _db.HrmDb.ExecuteNonQueryAsync(sql, new
            {
                request.PeriodId,
                request.YearNum,
                request.MonthNum,
                FromDate = request.FromDate.Date,
                ToDate = request.ToDate.Date,
                request.StandardWorkDays
            }, ct: ct).ConfigureAwait(false);
        }

        public async Task<List<EmployeeKpiDetailDto>> CalculateKpiFromTasksAsync(string periodId, string? employeeId, string? calculatedBy, CancellationToken ct = default)
        {
            const string execSql = "EXEC [dbo].[sp_CalculateEmployeeKpiFromTasks] @PeriodId = @PeriodId, @IdEmployee = @IdEmployee, @CalculatedBy = @CalculatedBy;";
            await _db.HrmDb.ExecuteNonQueryAsync(execSql, new { PeriodId = periodId, IdEmployee = employeeId, CalculatedBy = calculatedBy }, ct: ct).ConfigureAwait(false);
            return await GetKpiDetailsAsync(periodId, employeeId, ct).ConfigureAwait(false);
        }

        public async Task<List<EmployeeKpiDetailDto>> GetKpiDetailsAsync(string periodId, string? employeeId = null, CancellationToken ct = default)
        {
            const string sql = @"
SELECT * FROM [dbo].[vw_EmployeeKpiDetail]
WHERE [PeriodId] = @PeriodId AND (@IdEmployee IS NULL OR [IdEmployee] = @IdEmployee)
ORDER BY [KpiScore10] DESC, [IdEmployee] ASC;";

            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, new { PeriodId = periodId, IdEmployee = employeeId }, ct: ct).ConfigureAwait(false);
            List<EmployeeKpiDetailDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new EmployeeKpiDetailDto
                {
                    KpiSummaryId = HrmDataMapper.GetLong(r, "KpiSummaryId"),
                    PeriodId = HrmDataMapper.GetString(r, "PeriodId"),
                    YearNum = HrmDataMapper.GetShort(r, "YearNum"),
                    MonthNum = HrmDataMapper.GetByte(r, "MonthNum"),
                    IdEmployee = HrmDataMapper.GetString(r, "IdEmployee"),
                    EmployeeName = HrmDataMapper.GetString(r, "EmployeeName"),
                    DepartmentName = HrmDataMapper.GetNullableString(r, "DepartmentName"),
                    TotalTasks = HrmDataMapper.GetInt(r, "TotalTasks"),
                    CompletedTasks = HrmDataMapper.GetInt(r, "CompletedTasks"),
                    OnTimeTasks = HrmDataMapper.GetInt(r, "OnTimeTasks"),
                    TotalWeight = HrmDataMapper.GetDecimal(r, "TotalWeight"),
                    KpiScore10 = HrmDataMapper.GetDecimal(r, "KpiScore10"),
                    KpiStar5 = HrmDataMapper.GetDecimal(r, "KpiStar5"),
                    KpiGrade = HrmDataMapper.GetNullableString(r, "KpiGrade"),
                    KpiBonusRate = HrmDataMapper.GetDecimal(r, "KpiBonusRate"),
                    KpiBonusAmount = HrmDataMapper.GetDecimal(r, "KpiBonusAmount"),
                    CalculatedAt = HrmDataMapper.GetDateTime(r, "CalculatedAt")
                });
            }
            return list;
        }

        public async Task<List<PayrollSummaryDto>> CalculateVnPayrollAsync(string periodId, string? employeeId, string? calculatedBy, CancellationToken ct = default)
        {
            const string execSql = "EXEC [dbo].[sp_CalculateVnPayroll] @PeriodId = @PeriodId, @IdEmployee = @IdEmployee, @CalculatedBy = @CalculatedBy;";
            await _db.HrmDb.ExecuteNonQueryAsync(execSql, new { PeriodId = periodId, IdEmployee = employeeId, CalculatedBy = calculatedBy }, ct: ct).ConfigureAwait(false);
            return await GetPayrollSummariesAsync(periodId, employeeId, ct).ConfigureAwait(false);
        }

        public async Task<List<PayrollSummaryDto>> GetPayrollSummariesAsync(string periodId, string? employeeId = null, CancellationToken ct = default)
        {
            const string sql = @"
SELECT * FROM [dbo].[vw_PayrollSummary]
WHERE [PeriodId] = @PeriodId AND (@IdEmployee IS NULL OR [IdEmployee] = @IdEmployee)
ORDER BY [IdEmployee] ASC;";

            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, new { PeriodId = periodId, IdEmployee = employeeId }, ct: ct).ConfigureAwait(false);
            List<PayrollSummaryDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new PayrollSummaryDto
                {
                    PayId = HrmDataMapper.GetString(r, "PayId"),
                    PeriodId = HrmDataMapper.GetNullableString(r, "PeriodId"),
                    IdEmployee = HrmDataMapper.GetString(r, "IdEmployee"),
                    EmployeeName = HrmDataMapper.GetString(r, "EmployeeName"),
                    DepartmentName = HrmDataMapper.GetNullableString(r, "DepartmentName"),
                    PositionName = HrmDataMapper.GetNullableString(r, "PositionName"),
                    BaseSalary = HrmDataMapper.GetDecimal(r, "BaseSalary"),
                    InsuranceSalary = HrmDataMapper.GetDecimal(r, "InsuranceSalary"),
                    TotalWorkDay = HrmDataMapper.GetDecimal(r, "TotalWorkDay"),
                    ActualBasePay = HrmDataMapper.GetDecimal(r, "ActualBasePay"),
                    OvertimePay = HrmDataMapper.GetDecimal(r, "OvertimePay"),
                    Allowance = HrmDataMapper.GetDecimal(r, "Allowance"),
                    NonTaxableAllowance = HrmDataMapper.GetDecimal(r, "NonTaxableAllowance"),
                    Bonus = HrmDataMapper.GetDecimal(r, "Bonus"),
                    KpiBonus = HrmDataMapper.GetDecimal(r, "KpiBonus"),
                    KpiScore10 = HrmDataMapper.GetNullableDecimal(r, "KpiScore10"),
                    KpiStar5 = HrmDataMapper.GetNullableDecimal(r, "KpiStar5"),
                    KpiGrade = HrmDataMapper.GetNullableString(r, "KpiGrade"),
                    GrossSalary = HrmDataMapper.GetDecimal(r, "GrossSalary"),
                    SocialInsurance = HrmDataMapper.GetDecimal(r, "SocialInsurance"),
                    HealthInsurance = HrmDataMapper.GetDecimal(r, "HealthInsurance"),
                    UnemploymentInsurance = HrmDataMapper.GetDecimal(r, "UnemploymentInsurance"),
                    PersonalDeduction = HrmDataMapper.GetDecimal(r, "PersonalDeduction"),
                    DependentDeduction = HrmDataMapper.GetDecimal(r, "DependentDeduction"),
                    TaxableIncome = HrmDataMapper.GetDecimal(r, "TaxableIncome"),
                    PIT = HrmDataMapper.GetDecimal(r, "PIT"),
                    NetSalary = HrmDataMapper.GetDecimal(r, "NetSalary"),
                    PayrollStatus = HrmDataMapper.GetString(r, "PayrollStatus")
                });
            }
            return list;
        }
    }
}
