// Thêm mới: Giao diện tầng giao tiếp HTTP với Contellation.API (thuần BCL HttpClient + ObjectMapper).
using DTO.Authentication;
using DTO.HRM;
using DTO.Interfaces.Authentication;
using DTO.Interfaces.HRM;

namespace Systems.Interfaces
{
    /// <summary>
    /// Hợp đồng gọi các endpoint xác thực, phân quyền menu và dữ liệu tổng quan HRM từ Contellation.API.
    /// </summary>
    public interface In_HrmApiClient
    {
        /// <summary>Đăng nhập hệ thống qua POST /api/hrm/auth/login.</summary>
        Task<In_LoginResponse> LoginAsync(In_Login request, CancellationToken ct = default);

        /// <summary>Làm mới AccessToken qua POST /api/hrm/auth/refresh.</summary>
        Task<In_LoginResponse> RefreshTokenAsync(CancellationToken ct = default);

        /// <summary>Đăng xuất và thu hồi RefreshToken qua POST /api/hrm/auth/logout.</summary>
        Task LogoutAsync(CancellationToken ct = default);

        /// <summary>Lấy danh sách công ty được phép xem qua GET /api/hrm/auth/me/companies.</summary>
        Task<(string ActiveCompanyId, List<En_Company> Companies)> GetMyCompaniesAsync(CancellationToken ct = default);

        /// <summary>Chuyển đổi công ty làm việc qua POST /api/hrm/auth/switch-company và cấp lại JWT.</summary>
        Task<In_LoginResponse> SwitchCompanyAsync(string companyId, CancellationToken ct = default);

        /// <summary>Lấy danh sách phân hệ được cấp quyền qua GET /api/hrm/auth/me/modules.</summary>
        Task<List<En_AppModule>> GetMyModulesAsync(CancellationToken ct = default);

        /// <summary>Lấy cây menu hiệu lực theo phân hệ và vai trò qua GET /api/hrm/menus/my.</summary>
        Task<List<En_UserMenuTreeNode>> GetMyMenusAsync(string? moduleCode = null, CancellationToken ct = default);

        /// <summary>Lấy danh sách hồ sơ nhân sự hiện hành qua GET /api/hrm/employees.</summary>
        Task<List<En_EmployeeProfile>> GetEmployeesAsync(CancellationToken ct = default);

        /// <summary>Lấy dữ liệu chấm công theo khoảng ngày qua GET /api/hrm/attendance.</summary>
        Task<List<En_AttendanceDetail>> GetAttendanceAsync(DateTime? fromDate = null, DateTime? toDate = null, CancellationToken ct = default);

        /// <summary>Lấy danh sách To-do Task qua GET /api/hrm/tasks.</summary>
        Task<List<En_TodoTask>> GetTasksAsync(CancellationToken ct = default);

        /// <summary>Lấy danh sách vi phạm qua GET /api/hrm/violations.</summary>
        Task<List<En_EmployeeViolation>> GetViolationsAsync(int pageSize = 50, CancellationToken ct = default);

        /// <summary>Lấy danh sách đơn từ chấm công qua GET /api/hrm/attendance-requests.</summary>
        Task<List<En_AttendanceRequest>> GetAttendanceRequestsAsync(int pageSize = 50, CancellationToken ct = default);

        /// <summary>Lấy danh sách hợp đồng lao động qua GET /api/hrm/contracts.</summary>
        Task<List<En_EmploymentContract>> GetContractsAsync(int pageSize = 50, CancellationToken ct = default);

        /// <summary>Lấy danh sách giấy tờ hẹn nộp quá hạn qua GET /api/hrm/employee-records/required-documents/overdue.</summary>
        Task<List<En_EmployeeRequiredDocument>> GetOverdueDocumentsAsync(CancellationToken ct = default);

        /// <summary>Lấy danh sách kỳ lương qua GET /api/hrm/periods.</summary>
        Task<List<En_PayrollPeriod>> GetPayrollPeriodsAsync(CancellationToken ct = default);

        /// <summary>Lấy bảng tổng hợp lương theo kỳ qua GET /api/hrm/payroll.</summary>
        Task<List<En_PayrollSummary>> GetPayrollSummariesAsync(string periodId, CancellationToken ct = default);

        /// <summary>Lấy bảng tổng hợp KPI theo kỳ qua GET /api/hrm/kpi.</summary>
        Task<List<En_EmployeeKpiDetail>> GetKpiDetailsAsync(string periodId, CancellationToken ct = default);
    }
}
