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
        // Sửa: Giữ phương thức cũ để tương thích với danh mục trước 01/07/2025.
        [System.Obsolete("Dùng GetProvinces2025Async.")]
        Task<List<En_VnProvince>> GetProvincesAsync(CancellationToken ct = default);
        // Sửa: Giữ phương thức cũ để tương thích với danh mục trước 01/07/2025.
        [System.Obsolete("Địa giới mới không còn cấp Quận/Huyện; dùng GetWardsByProvince2025Async.")]
        Task<List<En_VnDistrict>> GetDistrictsAsync(int provinceId, CancellationToken ct = default);
        // Sửa: Giữ phương thức cũ để tương thích với danh mục trước 01/07/2025.
        [System.Obsolete("Dùng GetWardsByProvince2025Async.")]
        Task<List<En_VnWard>> GetWardsAsync(int districtId, CancellationToken ct = default);

        // Thêm mới: Lấy danh mục hành chính 2 cấp từ 01/07/2025.
        /// <summary>Lấy 34 Tỉnh/Thành phố theo địa giới mới.</summary>
        /// <param name="ct">Token hủy thao tác.</param>
        /// <returns>Danh sách Tỉnh/Thành phố mới.</returns>
        Task<List<En_VnProvince2025>> GetProvinces2025Async(CancellationToken ct = default);
        /// <summary>Lấy Phường/Xã/Đặc khu theo Tỉnh/Thành phố mới.</summary>
        /// <param name="provinceId">Mã Tỉnh/Thành phố mới.</param>
        /// <param name="ct">Token hủy thao tác.</param>
        /// <returns>Danh sách Phường/Xã/Đặc khu.</returns>
        Task<List<En_VnWard2025>> GetWardsByProvince2025Async(int provinceId, CancellationToken ct = default);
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

        // Thêm mới: 04.1 To-do Kanban (lọc nhiệm vụ, tạo mới, chuyển bước 3 giai đoạn, đánh giá, bình luận & lịch sử).
        Task<List<En_TodoTask>> GetTasksAsync(string? assignedToId, string? departmentId, string? status, CancellationToken ct = default);
        Task<Guid> CreateTaskAsync(In_TodoTaskCore request, CancellationToken ct = default);
        Task TransitionTaskStageAsync(Guid taskId, In_UpdateTaskStageRequest request, CancellationToken ct = default);
        Task EvaluateTaskAsync(Guid taskId, In_EvaluateTaskRequest request, CancellationToken ct = default);
        Task<List<En_TodoTaskComment>> GetTaskCommentsAsync(Guid taskId, CancellationToken ct = default);
        Task<long> AddTaskCommentAsync(Guid taskId, In_TodoTaskComment request, CancellationToken ct = default);
        Task<List<En_TodoTaskHistory>> GetTaskHistoryAsync(Guid taskId, CancellationToken ct = default);

        // Thêm mới: 04.2 Tính lương chuẩn VN & 04.3 Đánh giá KPI (tạo kỳ lương, chạy tính lương & tính KPI).
        Task CreatePayrollPeriodAsync(In_PayrollPeriod request, CancellationToken ct = default);
        Task<List<En_PayrollSummary>> CalculatePayrollAsync(In_PeriodEmployeeRequest request, CancellationToken ct = default);
        Task<List<En_EmployeeKpiDetail>> CalculateKpiAsync(In_PeriodEmployeeRequest request, CancellationToken ct = default);

        // Thêm mới: 05.1 Vi phạm & Kỷ luật (loại vi phạm, biên bản, duyệt/xóa, chứng cứ, khiếu nại & xử lý khiếu nại).
        Task<List<En_ViolationType>> GetViolationTypesAsync(CancellationToken ct = default);
        Task CreateViolationTypeAsync(In_ViolationType request, CancellationToken ct = default);
        Task<int> CreateViolationAsync(In_EmployeeViolation request, CancellationToken ct = default);
        Task ApproveViolationAsync(int id, bool approve, CancellationToken ct = default);
        Task DeleteViolationAsync(int id, CancellationToken ct = default);
        Task<List<En_EmployeeViolationEvidence>> GetViolationEvidencesAsync(int violationId, CancellationToken ct = default);
        Task<int> AddViolationEvidenceAsync(int violationId, In_EmployeeViolationEvidence request, CancellationToken ct = default);
        Task<List<En_EmployeeViolationAppeal>> GetViolationAppealsAsync(int? violationId = null, string? status = null, CancellationToken ct = default);
        Task<int> SubmitViolationAppealAsync(In_EmployeeViolationAppeal request, CancellationToken ct = default);
        Task StartViolationAppealReviewAsync(int appealId, CancellationToken ct = default);
        Task ResolveViolationAppealAsync(int appealId, In_ResolveAppealRequest request, CancellationToken ct = default);

        // Thêm mới: 05.2 Khen thưởng (loại khen thưởng, quyết định, phê duyệt).
        Task<List<En_RewardType>> GetRewardTypesAsync(CancellationToken ct = default);
        Task CreateRewardTypeAsync(In_RewardType request, CancellationToken ct = default);
        Task<List<En_EmployeeReward>> GetRewardsAsync(string? employeeId = null, int pageSize = 50, CancellationToken ct = default);
        Task<int> CreateRewardAsync(In_EmployeeReward request, CancellationToken ct = default);
        Task ApproveRewardAsync(int id, bool approve, CancellationToken ct = default);

        // Thêm mới: 05.3 Hợp đồng · Tài sản · Đào tạo (cập nhật hợp đồng, tài sản, cấp phát, khóa học, ghi danh).
        Task UpdateContractAsync(In_EmploymentContract request, CancellationToken ct = default);
        Task<List<En_CompanyAsset>> GetAssetsAsync(int pageSize = 50, CancellationToken ct = default);
        Task CreateAssetAsync(In_CompanyAsset request, CancellationToken ct = default);
        Task<List<En_EmployeeAssetAssignment>> GetAssetAssignmentsAsync(string? employeeId = null, int pageSize = 50, CancellationToken ct = default);
        Task<int> AssignAssetAsync(In_EmployeeAssetAssignment request, CancellationToken ct = default);
        Task<List<En_TrainingCourse>> GetTrainingCoursesAsync(int pageSize = 50, CancellationToken ct = default);
        Task CreateTrainingCourseAsync(In_TrainingCourse request, CancellationToken ct = default);
        Task<List<En_TrainingEnrollment>> GetTrainingEnrollmentsAsync(string? courseId = null, string? employeeId = null, int pageSize = 50, CancellationToken ct = default);
        Task<int> EnrollTrainingAsync(In_TrainingEnrollment request, CancellationToken ct = default);

        // Thêm mới: 06.1 Phân quyền (Menu, API Endpoint, Vai trò, Ánh xạ Menu-API, Quyền Menu theo Vai trò).
        Task<List<En_AppMenu>> GetAllMenusAsync(string? moduleId = null, CancellationToken ct = default);
        Task CreateMenuAsync(In_AppMenu request, CancellationToken ct = default);
        Task<List<En_AppApiEndpoint>> GetAllEndpointsAsync(string? moduleId = null, CancellationToken ct = default);
        Task CreateEndpointAsync(In_AppApiEndpoint request, CancellationToken ct = default);
        Task<List<En_RoleInfo>> GetAllRolesAsync(CancellationToken ct = default);
        Task<List<En_MenuApiMapping>> GetMenuApiMappingsAsync(string? menuId = null, CancellationToken ct = default);
        Task<int> CreateMenuApiMappingAsync(In_MenuApiMapping request, CancellationToken ct = default);
        Task<List<En_RoleMenuAccess>> GetRoleMenuGrantsAsync(string? roleId = null, string? menuId = null, CancellationToken ct = default);
        Task<int> GrantRoleMenuAsync(In_RoleMenuAccess request, CancellationToken ct = default);

        // Thêm mới: 06.2 Nhắn tin nội bộ (hội thoại, tạo hội thoại, tin nhắn, gửi tin, đánh dấu đã đọc).
        Task<List<En_ChatConversation>> GetChatConversationsAsync(string? employeeId = null, CancellationToken ct = default);
        Task<Guid> CreateChatConversationAsync(In_CreateConversationRequest request, CancellationToken ct = default);
        Task<List<En_ChatMessage>> GetChatMessagesAsync(Guid conversationId, int limit = 80, CancellationToken ct = default);
        Task<long> SendChatMessageAsync(Guid conversationId, In_SendMessageRequest request, CancellationToken ct = default);
        Task MarkChatReadAsync(Guid conversationId, In_MarkMessageReadRequest request, CancellationToken ct = default);

        // Thêm mới: Máy chấm công, ánh xạ nhân sự, lịch sử nhập và nhập tệp CSV/TXT (03.4).
        Task<List<En_AttendanceDevice>> GetAttendanceDevicesAsync(CancellationToken ct = default);
        Task CreateAttendanceDeviceAsync(In_AttendanceDevice request, CancellationToken ct = default);
        Task UpdateAttendanceDeviceAsync(string id, In_AttendanceDevice request, CancellationToken ct = default);
        Task DeleteAttendanceDeviceAsync(string id, CancellationToken ct = default);
        Task<(bool Success, string Message)> TestAttendanceDeviceAsync(string id, CancellationToken ct = default);
        Task<En_AttendanceImportLog> SyncAttendanceDeviceAsync(string id, CancellationToken ct = default);
        Task<En_AttendanceImportLog> ImportAttendanceFileAsync(In_AttendanceFileImportRequest request, CancellationToken ct = default);
        Task<List<En_AttendanceDeviceUserMap>> GetDeviceUserMapsAsync(string deviceId, CancellationToken ct = default);
        Task UpsertDeviceUserMapAsync(In_AttendanceDeviceUserMap request, CancellationToken ct = default);
        Task DeleteDeviceUserMapAsync(long mapId, CancellationToken ct = default);
        Task<List<En_AttendanceImportLog>> GetAttendanceImportLogsAsync(string? deviceId = null, CancellationToken ct = default);

        // Thêm mới: Cấu hình Wi-Fi nội bộ chấm công theo công ty (03.4).
        Task<List<En_CompanyWifiRule>> GetCompanyWifiRulesAsync(CancellationToken ct = default);
        Task CreateCompanyWifiRuleAsync(In_CompanyWifiRule request, CancellationToken ct = default);
        Task UpdateCompanyWifiRuleAsync(string id, In_CompanyWifiRule request, CancellationToken ct = default);
        Task DeleteCompanyWifiRuleAsync(string id, CancellationToken ct = default);

        // Thêm mới: QR đăng nhập Desktop (A3), QR chấm công xoay vòng & chấm công Kiosk (A2, B2).
        Task<(string Token, string QrPayload, string QrPngBase64, int LifetimeSeconds)> CreateLoginQrAsync(string? requestedCompanyId = null, CancellationToken ct = default);
        Task<(string Status, In_LoginResponse? Login, string? Message)> PollLoginQrAsync(string token, CancellationToken ct = default);
        Task<(string Token, string QrPayload, string QrPngBase64, int RotateAfterSeconds)> IssueCheckInQrAsync(CancellationToken ct = default);
        Task<string> MobileCheckInAsync(In_MobileCheckInRequest request, CancellationToken ct = default);
        Task<string> KioskLoginPunchAsync(In_KioskPunchRequest request, CancellationToken ct = default);
    }
}
