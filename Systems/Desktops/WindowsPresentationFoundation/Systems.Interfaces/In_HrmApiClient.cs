// Thay đổi: Bổ sung đầy đủ các phương thức gọi API cho 7 màn hình Core HRM (02.1–02.4 Nhân sự, 03.1–03.3 Chấm công & Đơn từ).
using DTO.Authentication;
using DTO.HRM;
using DTO.Interfaces.Authentication;
using DTO.Interfaces.HRM;

namespace Systems.Interfaces
{
    /// <summary>
    /// Giao diện dịch vụ HTTP thuần BCL gọi toàn bộ API của hệ thống Contellation HRM.
    /// </summary>
    public interface In_HrmApiClient
    {
        Task<In_LoginResponse> LoginAsync(In_Login request, CancellationToken ct = default);
        Task<In_LoginResponse> RefreshTokenAsync(CancellationToken ct = default);
        Task LogoutAsync(CancellationToken ct = default);
        Task<(string ActiveCompanyId, List<En_Company> Companies)> GetMyCompaniesAsync(CancellationToken ct = default);
        Task<In_LoginResponse> SwitchCompanyAsync(string companyId, CancellationToken ct = default);
        Task<List<En_AppModule>> GetMyModulesAsync(CancellationToken ct = default);
        Task<List<En_UserMenuTreeNode>> GetMyMenusAsync(string? moduleCode = null, CancellationToken ct = default);

        // 02.1 & 02.2 & 02.3: Hồ sơ nhân sự, địa chỉ hành chính 3 cấp VN, liên hệ, gia đình, ngân hàng, hợp đồng, giấy tờ hẹn nộp, thử việc.
        // Giữ nguyên chữ ký gốc để tương thích HrmDashboardAggregator và unit test hiện có.
        Task<List<En_EmployeeProfile>> GetEmployeesAsync(CancellationToken ct = default);
        Task<List<En_EmployeeProfile>> GetEmployeesAsync(string? departmentId, string? keyword, CancellationToken ct = default);
        Task<List<En_AttendanceDetail>> GetAttendanceAsync(DateTime? fromDate = null, DateTime? toDate = null, CancellationToken ct = default);
        Task<List<En_TodoTask>> GetTasksAsync(CancellationToken ct = default);
        Task<List<En_EmployeeViolation>> GetViolationsAsync(int pageSize = 50, CancellationToken ct = default);
        Task<En_EmployeeProfile> GetEmployeeByIdAsync(string employeeId, CancellationToken ct = default);
        Task<string> CreateEmployeeAsync(In_CreateEmployeeRequest request, CancellationToken ct = default);
        Task UpdateEmployeeAsync(string employeeId, In_UpdateEmployeeRequest request, CancellationToken ct = default);
        Task DeleteEmployeeAsync(string employeeId, CancellationToken ct = default);
        Task<List<En_EmployeeAddress>> GetEmployeeAddressesAsync(string employeeId, CancellationToken ct = default);
        Task<int> AddEmployeeAddressAsync(string employeeId, In_EmployeeAddressBase request, CancellationToken ct = default);
        Task<List<En_EmployeeContact>> GetEmployeeContactsAsync(string employeeId, CancellationToken ct = default);
        Task<int> AddEmployeeContactAsync(string employeeId, In_EmployeeContact request, CancellationToken ct = default);
        Task<List<En_VnProvince>> GetProvincesAsync(CancellationToken ct = default);
        Task<List<En_VnDistrict>> GetDistrictsAsync(int provinceId, CancellationToken ct = default);
        Task<List<En_VnWard>> GetWardsAsync(int districtId, CancellationToken ct = default);
        Task<List<En_Department>> GetDepartmentsAsync(CancellationToken ct = default);
        Task<List<En_CompanyPosition>> GetPositionsAsync(CancellationToken ct = default);
        Task<List<En_EmployeeFamily>> GetEmployeeFamilyAsync(string employeeId, CancellationToken ct = default);
        Task<int> AddEmployeeFamilyAsync(In_EmployeeFamily request, CancellationToken ct = default);
        Task<List<En_EmployeeBankAccount>> GetEmployeeBankAccountsAsync(string employeeId, CancellationToken ct = default);
        Task<int> AddEmployeeBankAccountAsync(In_EmployeeBankAccount request, CancellationToken ct = default);
        Task<List<En_EmploymentContract>> GetContractsAsync(int pageSize = 50, CancellationToken ct = default);
        Task<List<En_EmploymentContract>> GetContractsAsync(int pageSize, string? employeeId, CancellationToken ct = default);
        Task<int> CreateContractAsync(In_EmploymentContract request, CancellationToken ct = default);
        Task<List<En_EmployeeRequiredDocument>> GetEmployeeRequiredDocumentsAsync(string employeeId, CancellationToken ct = default);
        Task<int> AddEmployeeRequiredDocumentAsync(In_EmployeeRequiredDocument request, CancellationToken ct = default);
        Task<List<En_EmployeeRequiredDocument>> GetOverdueDocumentsAsync(CancellationToken ct = default);
        Task<List<En_EmployeeProbationEvaluation>> GetEmployeeProbationEvaluationsAsync(string employeeId, CancellationToken ct = default);
        Task<int> AddEmployeeProbationEvaluationAsync(In_EmployeeProbationEvaluation request, CancellationToken ct = default);

        // 03.1: Cấu hình ca làm việc (Hành chính, Part-time, Ca gãy kèm khung giờ) và chế độ công.
        Task<List<En_ShiftType>> GetShiftTypesAsync(CancellationToken ct = default);
        Task<List<En_WorkShift>> GetWorkShiftsAsync(string? shiftTypeId = null, CancellationToken ct = default);
        Task<string> CreateWorkShiftAsync(In_WorkShift shift, CancellationToken ct = default);
        Task<List<En_WorkRegime>> GetWorkRegimesAsync(CancellationToken ct = default);

        // 03.2: Phân ca nhân sự, chấm công chi tiết và quản lý khóa kỳ công.
        Task<List<En_EmployeeShiftSchedule>> GetSchedulesAsync(string? employeeId = null, DateTime? fromDate = null, DateTime? toDate = null, CancellationToken ct = default);
        Task<long> CreateScheduleAsync(In_EmployeeShiftSchedule request, CancellationToken ct = default);
        Task<List<En_AttendanceDetail>> GetAttendanceDetailsAsync(string? employeeId = null, DateTime? fromDate = null, DateTime? toDate = null, CancellationToken ct = default);
        Task<long> CheckInAsync(In_AttendanceCheckRequest request, CancellationToken ct = default);
        Task CheckOutAsync(In_AttendanceCheckRequest request, CancellationToken ct = default);
        Task<List<En_AttendancePeriod>> GetAttendancePeriodsAsync(int? year = null, CancellationToken ct = default);
        Task LockAttendancePeriodAsync(string periodId, string? note = null, CancellationToken ct = default);
        Task UnlockAttendancePeriodAsync(string periodId, CancellationToken ct = default);

        // 03.3: Đơn từ chấm công, phê duyệt và số dư phép năm.
        Task<List<En_AttendanceRequest>> GetAttendanceRequestsAsync(int pageSize = 50, CancellationToken ct = default);
        Task<List<En_AttendanceRequest>> GetAttendanceRequestsAsync(int pageSize, string? employeeId, string? requestType, string? status, CancellationToken ct = default);
        Task<long> SubmitAttendanceRequestAsync(In_AttendanceRequest request, CancellationToken ct = default);
        Task ApproveAttendanceRequestAsync(long id, bool approve, string? note = null, CancellationToken ct = default);
        Task<List<En_EmployeeLeaveBalance>> GetLeaveBalancesAsync(string? employeeId = null, int? year = null, CancellationToken ct = default);

        // Tổng hợp Dashboard 01.2.
        Task<List<En_PayrollPeriod>> GetPayrollPeriodsAsync(CancellationToken ct = default);
        Task<List<En_PayrollSummary>> GetPayrollSummariesAsync(string periodId, CancellationToken ct = default);
        Task<List<En_EmployeeKpiDetail>> GetKpiDetailsAsync(string periodId, CancellationToken ct = default);
    }
}
