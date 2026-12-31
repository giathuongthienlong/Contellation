// Thêm mới: Bộ tổng hợp số liệu thực từ các endpoint Contellation.API cho màn hình 01.2 Dashboard, tự chịu lỗi từng nguồn nếu tài khoản bị giới hạn quyền.
using DTO.HRM;
using DTO.Interfaces.Authentication;
using System.Globalization;
using Systems.Interfaces;
using Systems.Interfaces.Enums;
using Systems.ViewModels.Models;

namespace Systems.ViewModels.Services
{
    /// <summary>
    /// Gọi song song các endpoint HRM thật và tổng hợp thành <see cref="In_DashboardSummary"/>.
    /// </summary>
    public sealed class HrmDashboardAggregator
    {
        private static readonly CultureInfo _viCulture = CultureInfo.GetCultureInfo("vi-VN");
        private readonly In_HrmApiClient _apiClient;
        private readonly In_HrmSessionStore _session;

        public HrmDashboardAggregator(In_HrmApiClient apiClient, In_HrmSessionStore session)
        {
            _apiClient = apiClient;
            _session = session;
        }

        public async Task<In_DashboardSummary> LoadSummaryAsync(CancellationToken ct = default)
        {
            DateTime today = DateTime.Today;
            var warnings = new List<string>();

            Task<List<En_EmployeeProfile>> empTask = SafeFetchAsync(() => _apiClient.GetEmployeesAsync(ct), "nhân sự", warnings);
            Task<List<En_AttendanceDetail>> attTask = SafeFetchAsync(() => _apiClient.GetAttendanceAsync(today, today, ct), "chấm công hôm nay", warnings);
            Task<List<En_TodoTask>> todoTask = SafeFetchAsync(() => _apiClient.GetTasksAsync(ct), "công việc", warnings);
            Task<List<En_EmployeeViolation>> violTask = SafeFetchAsync(() => _apiClient.GetViolationsAsync(50, ct), "vi phạm", warnings);
            Task<List<En_AttendanceRequest>> reqTask = SafeFetchAsync(() => _apiClient.GetAttendanceRequestsAsync(50, ct), "đơn từ", warnings);
            Task<List<En_EmploymentContract>> contractTask = SafeFetchAsync(() => _apiClient.GetContractsAsync(50, ct), "hợp đồng", warnings);
            Task<List<En_EmployeeRequiredDocument>> docTask = SafeFetchAsync(() => _apiClient.GetOverdueDocumentsAsync(ct), "giấy tờ hẹn nộp", warnings);
            Task<List<En_PayrollPeriod>> periodTask = SafeFetchAsync(() => _apiClient.GetPayrollPeriodsAsync(ct), "kỳ lương", warnings);

            await Task.WhenAll(empTask, attTask, todoTask, violTask, reqTask, contractTask, docTask, periodTask);

            List<En_EmployeeProfile> employees = await empTask;
            List<En_AttendanceDetail> attendances = await attTask;
            List<En_TodoTask> tasks = await todoTask;
            List<En_EmployeeViolation> violations = await violTask;
            List<En_AttendanceRequest> requests = await reqTask;
            List<En_EmploymentContract> contracts = await contractTask;
            List<En_EmployeeRequiredDocument> overdueDocs = await docTask;
            List<En_PayrollPeriod> periods = await periodTask;

            En_PayrollPeriod? latestPeriod = periods
                .OrderByDescending(p => p.YearNum)
                .ThenByDescending(p => p.MonthNum)
                .FirstOrDefault();

            List<En_PayrollSummary> payrolls = new();
            List<En_EmployeeKpiDetail> kpis = new();
            if (latestPeriod is not null && !string.IsNullOrWhiteSpace(latestPeriod.PeriodId))
            {
                Task<List<En_PayrollSummary>> payTask = SafeFetchAsync(() => _apiClient.GetPayrollSummariesAsync(latestPeriod.PeriodId, ct), "bảng lương", warnings);
                Task<List<En_EmployeeKpiDetail>> kpiTask = SafeFetchAsync(() => _apiClient.GetKpiDetailsAsync(latestPeriod.PeriodId, ct), "KPI", warnings);
                await Task.WhenAll(payTask, kpiTask);
                payrolls = await payTask;
                kpis = await kpiTask;
            }

            string periodLabel = latestPeriod is not null
                ? $"Tháng {latestPeriod.MonthNum:D2}/{latestPeriod.YearNum}"
                : $"Tháng {today:MM/yyyy}";

            // 1. Cảnh báo nhanh (InfoBar)
            int pendingViolations = violations.Count(v => string.Equals(v.ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase));
            int expiringContracts = contracts.Count(c =>
                c.EndDate.HasValue
                && c.EndDate.Value.Date >= today
                && c.EndDate.Value.Date <= today.AddDays(30)
                && string.Equals(c.ContractStatus, "Active", StringComparison.OrdinalIgnoreCase));

            bool hasAlert = overdueDocs.Count > 0 || pendingViolations > 0 || expiringContracts > 0;
            string alertMsg = hasAlert
                ? $"Cảnh báo nhanh: {overdueDocs.Count} hồ sơ thiếu giấy tờ hẹn nộp · {pendingViolations} biên bản vi phạm chờ phê duyệt · {expiringContracts} hợp đồng lao động sắp hết hạn trong 30 ngày."
                : "Hệ thống ổn định: Chưa có cảnh báo giấy tờ quá hạn, vi phạm chờ duyệt hay hợp đồng sắp hết hạn trong 30 ngày.";

            // 2. Thẻ 1: Tổng nhân sự
            IReadOnlyList<In_Company> companies = _session.AccessibleCompanies;
            // Sửa: Tiêu đề và phân bổ theo công ty đang làm việc, không lấy toàn bộ công ty tài khoản được phép chuyển.
            // Đọc mặc định chỉ thuộc công ty đang chọn; công ty con chỉ hiện khi dữ liệu trả về thực sự có CompanyId của công ty con.
            List<In_Company> scopeCompanies = ResolveScopeCompanies(companies, _session.ActiveCompanyId, employees, payrolls);
            string scopeCodes = scopeCompanies.Count > 1
                ? string.Join(" + ", scopeCompanies.Select(c => ShortCompanyCode(c)))
                : ShortCompanyCode(scopeCompanies.FirstOrDefault() ?? companies.FirstOrDefault());

            int newThisMonth = employees.Count(e => e.HireDate.HasValue && e.HireDate.Value.Year == today.Year && e.HireDate.Value.Month == today.Month);

            // 3. Thẻ 2: Chấm công hôm nay
            int totalEmp = employees.Count;
            int presentCount = attendances.Count(a => a.CheckInTime.HasValue || string.Equals(a.AttendanceStatus, "Present", StringComparison.OrdinalIgnoreCase));
            int lateCount = attendances.Count(a => a.LateMinutes > 0);
            int leaveCount = requests.Count(r =>
                r.FromDateTime.Date <= today && r.ToDateTime.Date >= today
                && string.Equals(r.Status, "Approved", StringComparison.OrdinalIgnoreCase)
                && (r.RequestType.Contains("LEAVE", StringComparison.OrdinalIgnoreCase) || !string.IsNullOrWhiteSpace(r.LeaveTypeId)));
            double presentRate = totalEmp > 0 ? Math.Round(presentCount * 100.0 / totalEmp, 1) : 0;

            // 4. Thẻ 3: To-do Task đang chạy
            List<En_TodoTask> runningTasks = tasks.Where(t => !t.IsDeleted && !string.Equals(t.Status, "Completed", StringComparison.OrdinalIgnoreCase) && !string.Equals(t.Status, "Cancelled", StringComparison.OrdinalIgnoreCase)).ToList();
            int testingTasks = runningTasks.Count(t => string.Equals(t.Status, "Testing", StringComparison.OrdinalIgnoreCase) || string.Equals(t.Status, "PendingTest", StringComparison.OrdinalIgnoreCase));
            List<En_TodoTask> ratedTasks = tasks.Where(t => t.StarRating.HasValue).ToList();
            decimal avgStar = ratedTasks.Count > 0 ? Math.Round(ratedTasks.Average(t => t.StarRating!.Value), 1) : 0m;
            decimal avgScore = ratedTasks.Any(t => t.Score10.HasValue) ? Math.Round(ratedTasks.Where(t => t.Score10.HasValue).Average(t => t.Score10!.Value), 1) : 0m;

            // 5. Thẻ 4: Vi phạm tháng này
            List<En_EmployeeViolation> monthViolations = violations
                .Where(v => v.ViolationDate.Year == today.Year && v.ViolationDate.Month == today.Month)
                .ToList();
            int resolvedViolations = monthViolations.Count(v => string.Equals(v.ApprovalStatus, "Approved", StringComparison.OrdinalIgnoreCase));
            int monthPendingViolations = monthViolations.Count(v => string.Equals(v.ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase));

            // 6. Phân bổ theo Công ty con (Multi-Company)
            List<In_DashboardCompanyStat> companyStats = BuildCompanyStats(scopeCompanies, employees, attendances);

            // 7. Phê duyệt nhanh (Vi phạm, Đơn từ, Task chờ kiểm thử)
            List<In_DashboardApprovalItem> quickApprovals = BuildQuickApprovals(violations, requests, tasks, employees);

            // 8. Tóm tắt Kỳ lương & KPI
            List<In_DashboardPayrollRow> payrollRows = BuildPayrollRows(scopeCompanies, payrolls, kpis, latestPeriod);

            return new En_DashboardSummary
            {
                PeriodLabel = periodLabel,
                HasQuickAlert = true,
                QuickAlertMessage = alertMsg,
                TotalEmployeesTitle = string.IsNullOrWhiteSpace(scopeCodes) ? "TỔNG NHÂN SỰ" : $"TỔNG NHÂN SỰ ({scopeCodes})",
                TotalEmployeesValue = totalEmp.ToString("N0", _viCulture),
                TotalEmployeesSubtext = $"+{newThisMonth} nhân sự mới tháng {today.Month}",
                TodayAttendanceValue = $"{presentCount} / {totalEmp}",
                TodayAttendanceSubtext = $"{presentRate:0.0}% đi làm · {lateCount} đi muộn · {leaveCount} phép",
                ActiveTasksValue = runningTasks.Count.ToString("N0", _viCulture),
                ActiveTasksSubtext = $"{testingTasks} chờ kiểm thử · TB {avgStar:0.0}★ ({avgScore:0.0}đ)",
                MonthlyViolationsValue = $"{monthViolations.Count} vụ",
                MonthlyViolationsSubtext = $"{monthPendingViolations} chờ duyệt · {resolvedViolations} đã xử lý",
                CompanyStats = companyStats,
                QuickApprovals = quickApprovals,
                PayrollRows = payrollRows,
                WarningOrErrorMessage = warnings.Count > 0 ? $"Một số nguồn dữ liệu chưa tải được: {string.Join(", ", warnings)}." : null
            };
        }

        private async Task<List<T>> SafeFetchAsync<T>(Func<Task<List<T>>> action, string label, List<string> warnings)
        {
            try
            {
                return await action();
            }
            catch (HrmApiException ex) when (ex.StatusCode == 403)
            {
                // Tài khoản không có quyền đọc nguồn này -> bỏ qua êm ái, không báo lỗi đỏ.
                return new List<T>();
            }
            catch (Exception)
            {
                lock (warnings)
                    warnings.Add(label);
                return new List<T>();
            }
        }

        private static List<In_DashboardCompanyStat> BuildCompanyStats(
            IReadOnlyList<In_Company> companies,
            List<En_EmployeeProfile> employees,
            List<En_AttendanceDetail> attendances)
        {
            var result = new List<In_DashboardCompanyStat>();
            int total = Math.Max(1, employees.Count);
            double overallOnTime = attendances.Count > 0
                ? Math.Round(attendances.Count(a => a.LateMinutes == 0) * 100.0 / attendances.Count, 1)
                : 100.0;

            if (companies.Count == 0)
            {
                result.Add(new En_DashboardCompanyStat
                {
                    CompanyId = "ACTIVE",
                    CompanyName = "Đơn vị hiện tại",
                    EmployeeCount = employees.Count,
                    OnTimeRate = overallOnTime,
                    SummaryText = $"{employees.Count} nhân sự · {overallOnTime:0.0}% đúng giờ",
                    ProgressPercent = employees.Count > 0 ? 100 : 0,
                    BarColorIndex = 0
                });
                return result;
            }

            // Sửa: Đếm nhân sự theo CompanyId của từng hồ sơ, không dồn toàn bộ vào công ty đầu danh sách.
            for (int i = 0; i < companies.Count; i++)
            {
                In_Company comp = companies[i];
                int count = employees.Count(e => string.Equals(e.CompanyId, comp.Id, StringComparison.OrdinalIgnoreCase));
                if (companies.Count == 1 && count == 0 && employees.Count > 0 && employees.All(e => string.IsNullOrWhiteSpace(e.CompanyId)))
                    count = employees.Count;
                double pct = Math.Clamp(count * 100.0 / total, count > 0 ? 18 : 0, 100);
                result.Add(new En_DashboardCompanyStat
                {
                    CompanyId = comp.Id,
                    CompanyName = comp.DisplayName,
                    EmployeeCount = count,
                    OnTimeRate = overallOnTime,
                    SummaryText = $"{count} nhân sự · {overallOnTime:0.0}% đúng giờ",
                    ProgressPercent = pct,
                    BarColorIndex = i % 3
                });
            }

            return result;
        }

        private static List<In_DashboardApprovalItem> BuildQuickApprovals(
            List<En_EmployeeViolation> violations,
            List<En_AttendanceRequest> requests,
            List<En_TodoTask> tasks,
            List<En_EmployeeProfile> employees)
        {
            Dictionary<string, string> empNames = employees
                .GroupBy(e => e.IdEmployee)
                .ToDictionary(g => g.Key, g => g.First().DisplayName, StringComparer.OrdinalIgnoreCase);

            var items = new List<In_DashboardApprovalItem>();

            foreach (En_EmployeeViolation v in violations.Take(3))
            {
                string empName = empNames.TryGetValue(v.IdEmployee, out string? n) ? n : v.IdEmployee;
                items.Add(new En_DashboardApprovalItem
                {
                    Category = "Vi phạm",
                    EmployeeAndUnit = empName,
                    Content = string.IsNullOrWhiteSpace(v.Description) ? $"Loại vi phạm {v.IdViolationType}" : v.Description!,
                    StatusText = MapApprovalStatusVi(v.ApprovalStatus),
                    StatusKind = MapApprovalStatusKind(v.ApprovalStatus)
                });
            }

            foreach (En_AttendanceRequest r in requests.Take(3))
            {
                string empName = empNames.TryGetValue(r.IdEmployee, out string? n) ? n : r.IdEmployee;
                items.Add(new En_DashboardApprovalItem
                {
                    Category = MapRequestTypeVi(r.RequestType),
                    EmployeeAndUnit = empName,
                    Content = string.IsNullOrWhiteSpace(r.Reason) ? $"{r.FromDateTime:dd/MM} – {r.ToDateTime:dd/MM}" : r.Reason,
                    StatusText = MapApprovalStatusVi(r.Status),
                    StatusKind = MapApprovalStatusKind(r.Status)
                });
            }

            foreach (En_TodoTask t in tasks.Where(t => !t.IsDeleted).Take(2))
            {
                items.Add(new En_DashboardApprovalItem
                {
                    // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                    Category = "Công việc",
                    EmployeeAndUnit = string.IsNullOrWhiteSpace(t.AssignedToName) ? (t.AssignedToEmployeeId ?? "Chưa giao") : t.AssignedToName!,
                    Content = t.Title,
                    // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
                    StatusText = HrmTaskStatusText.Get(t.Status),
                    StatusKind = string.Equals(t.Status, "Completed", StringComparison.OrdinalIgnoreCase)
                        ? E_BadgeStatusKind.Success
                        : E_BadgeStatusKind.Info
                });
            }

            return items.Take(6).ToList();
        }

        private static List<In_DashboardPayrollRow> BuildPayrollRows(
            IReadOnlyList<In_Company> companies,
            List<En_PayrollSummary> payrolls,
            List<En_EmployeeKpiDetail> kpis,
            En_PayrollPeriod? period)
        {
            var rows = new List<In_DashboardPayrollRow>();
            if (payrolls.Count == 0 && companies.Count == 0)
                return rows;

            string statusText = period?.Status switch
            {
                "Locked" => "Đã khóa công",
                "Closed" or "Paid" => "Đã chốt lương",
                _ => "Đang tính"
            };
            E_BadgeStatusKind statusKind = period?.Status is "Locked" or "Closed" or "Paid"
                ? E_BadgeStatusKind.Success
                : E_BadgeStatusKind.Info;

            if (payrolls.Count > 0)
            {
                decimal gross = payrolls.Sum(p => p.GrossSalary);
                decimal ins = payrolls.Sum(p => p.SocialInsurance + p.HealthInsurance + p.UnemploymentInsurance);
                decimal pit = payrolls.Sum(p => p.PIT);
                decimal avgKpi10 = kpis.Count > 0 ? Math.Round(kpis.Average(k => k.KpiScore10), 1) : 0m;
                decimal avgStar = kpis.Count > 0 ? Math.Round(kpis.Average(k => k.KpiStar5), 1) : 0m;
                // Sửa: Tách dòng lương theo CompanyId thay vì ghi tất cả vào tên công ty đầu tiên.
                IEnumerable<IGrouping<string, En_PayrollSummary>> groups = payrolls.GroupBy(p => p.CompanyId ?? string.Empty, StringComparer.OrdinalIgnoreCase);
                foreach (IGrouping<string, En_PayrollSummary> group in groups)
                {
                    List<En_PayrollSummary> part = group.ToList();
                    decimal partGross = part.Sum(p => p.GrossSalary);
                    decimal partIns = part.Sum(p => p.SocialInsurance + p.HealthInsurance + p.UnemploymentInsurance);
                    decimal partPit = part.Sum(p => p.PIT);
                    In_Company? comp = companies.FirstOrDefault(c => string.Equals(c.Id, group.Key, StringComparison.OrdinalIgnoreCase));
                    string unitName = comp?.DisplayName ?? (string.IsNullOrWhiteSpace(group.Key) ? (companies.FirstOrDefault()?.DisplayName ?? "Đơn vị hiện tại") : group.Key);
                    HashSet<string> empIds = part.Select(p => p.IdEmployee).ToHashSet(StringComparer.OrdinalIgnoreCase);
                    List<En_EmployeeKpiDetail> partKpis = kpis.Where(k => empIds.Contains(k.IdEmployee)).ToList();
                    decimal partAvgKpi10 = partKpis.Count > 0 ? Math.Round(partKpis.Average(k => k.KpiScore10), 1) : 0m;
                    decimal partAvgStar = partKpis.Count > 0 ? Math.Round(partKpis.Average(k => k.KpiStar5), 1) : 0m;
                    rows.Add(new En_DashboardPayrollRow
                    {
                        UnitName = unitName,
                        EmployeeCount = part.Count,
                        GrossSalaryText = $"{partGross.ToString("N0", _viCulture)} đ",
                        InsuranceText = $"{partIns.ToString("N0", _viCulture)} đ",
                        PitText = $"{partPit.ToString("N0", _viCulture)} đ",
                        AvgKpiText = partKpis.Count > 0 ? $"{partAvgKpi10:0.0} / 10 ({partAvgStar:0.0}★)" : "—",
                        StatusText = statusText,
                        StatusKind = statusKind
                    });
                }
            }
            else
            {
                foreach (In_Company comp in companies)
                {
                    rows.Add(new En_DashboardPayrollRow
                    {
                        UnitName = comp.DisplayName,
                        EmployeeCount = 0,
                        GrossSalaryText = "0 đ",
                        InsuranceText = "0 đ",
                        PitText = "0 đ",
                        AvgKpiText = "—",
                        StatusText = statusText,
                        StatusKind = statusKind
                    });
                }
            }

            return rows;
        }


        /// <summary>
        /// Công ty thuộc phạm vi đang xem: công ty đang làm việc, cộng công ty con chỉ khi dữ liệu trả về có nhân sự hoặc lương của công ty con đó.
        /// </summary>
        private static List<In_Company> ResolveScopeCompanies(
            IReadOnlyList<In_Company> companies,
            string activeCompanyId,
            List<En_EmployeeProfile> employees,
            List<En_PayrollSummary> payrolls)
        {
            In_Company? active = companies.FirstOrDefault(c => string.Equals(c.Id, activeCompanyId, StringComparison.OrdinalIgnoreCase));
            var result = new List<In_Company>();
            if (active is not null)
                result.Add(active);

            HashSet<string> present = employees.Select(e => e.CompanyId)
                .Concat(payrolls.Select(p => p.CompanyId))
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (In_Company comp in companies)
            {
                if (active is not null && string.Equals(comp.Id, active.Id, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!present.Contains(comp.Id))
                    continue;
                // Chỉ nhận công ty con của công ty đang chọn, không đưa công ty cha hoặc công ty anh em vào phạm vi.
                bool child = active is not null && (
                    string.Equals(comp.ParentCompanyId, active.Id, StringComparison.OrdinalIgnoreCase)
                    || (!string.IsNullOrWhiteSpace(comp.HierarchyPath) && !string.IsNullOrWhiteSpace(active.HierarchyPath) && comp.HierarchyPath.StartsWith(active.HierarchyPath.TrimEnd('/') + "/", StringComparison.OrdinalIgnoreCase)));
                if (child)
                    result.Add(comp);
            }

            if (result.Count == 0 && companies.Count > 0)
                result.Add(companies[0]);
            return result;
        }

        private static string ShortCompanyCode(In_Company? comp)
        {
            if (comp is null) return string.Empty;
            string code = string.IsNullOrWhiteSpace(comp.CompanyCode) ? comp.Id : comp.CompanyCode;
            return code.StartsWith("CMP_", StringComparison.OrdinalIgnoreCase) ? code[4..] : code;
        }

        private static string MapApprovalStatusVi(string? status) => (status ?? string.Empty).ToUpperInvariant() switch
        {
            "APPROVED" => "Đã duyệt",
            "REJECTED" => "Từ chối",
            "TESTING" or "PENDINGTEST" => "Kiểm thử",
            _ => "Chờ duyệt"
        };

        private static E_BadgeStatusKind MapApprovalStatusKind(string? status) => (status ?? string.Empty).ToUpperInvariant() switch
        {
            "APPROVED" => E_BadgeStatusKind.Success,
            "REJECTED" => E_BadgeStatusKind.Error,
            "TESTING" or "PENDINGTEST" => E_BadgeStatusKind.Info,
            _ => E_BadgeStatusKind.Warning
        };

        private static string MapRequestTypeVi(string? requestType) => (requestType ?? string.Empty).ToUpperInvariant() switch
        {
            "LEAVE" or "ANNUAL_LEAVE" => "Nghỉ phép",
            // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
            "OVERTIME" or "OT" => "Làm thêm giờ",
            "LATE_ARRIVAL" => "Đi muộn",
            "EARLY_LEAVE" => "Về sớm",
            // Sửa: Nhận thêm mã ONLINE_WFH mà API lưu để Dashboard hiển thị đúng tên đơn làm từ xa.
            // Sửa: Dịch nội dung hiển thị sang tiếng Việt, giữ nguyên mã nội bộ.
            "ONLINE_WFH" or "WFH" => "Làm việc từ xa",
            "BUSINESS_TRIP" => "Công tác",
            _ => "Đơn từ"
        };
    }
}
