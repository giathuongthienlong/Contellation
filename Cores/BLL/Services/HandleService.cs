// Thay đổi: Đăng ký đầy đủ CacheService, MenuAuthorizationService và phân luồng có điều kiện cho toàn bộ BLL HRM/CRM theo cờ Shared Project.
using BLL.Authentication;
using BLL.Heplers.Caching;
using BLL.Interfaces;
using BLL.Interfaces.Authentication;
using BLL.Interfaces.Caching;
using Microsoft.Extensions.DependencyInjection;
#if CONTELLATION_CORE_HRM
using BLL.HRM;
using BLL.HRM.Adapters;
using BLL.Interfaces.HRM;
#endif
#if CONTELLATION_CORE_CRM
using BLL.CRM;
using BLL.Interfaces.CRM;
#endif

namespace BLL.Services
{
    /// <summary>
    /// Provides extension methods for configuring application services.
    /// </summary>
    public static class HandleService
    {
        public static void ConfigureServices(this IServiceCollection services)
        {
            services.AddSingleton<In_CacheService, InMemoryCacheService>();
            services.AddSingleton<In_HrmJwtService, HrmJwtService>();
            services.AddScoped<In_AuthService, AuthService>();
            services.AddScoped<In_MenuAuthorizationService, MenuAuthorizationService>();

#if CONTELLATION_CORE_HRM
            services.AddScoped<In_EmployeeService, EmployeeService>();
            services.AddScoped<In_ShiftAttendanceService, ShiftAttendanceService>();
            services.AddScoped<In_TodoTaskService, TodoTaskService>();
            services.AddScoped<In_PayrollKpiService, PayrollKpiService>();
            services.AddScoped<In_ChatService, ChatService>();
            services.AddScoped<In_ViolationTypeService, ViolationTypeService>();
            services.AddScoped<In_EmployeeViolationService, EmployeeViolationService>();
            services.AddScoped<In_EmployeeViolationEvidenceService, EmployeeViolationEvidenceService>();
            services.AddScoped<In_EmployeeViolationAppealService, EmployeeViolationAppealService>();
            services.AddScoped<In_RewardTypeService, RewardTypeService>();
            services.AddScoped<In_EmployeeRewardService, EmployeeRewardService>();
            services.AddScoped<In_EmploymentContractService, EmploymentContractService>();
            services.AddScoped<In_CompanyAssetService, CompanyAssetService>();
            services.AddScoped<In_EmployeeAssetAssignmentService, EmployeeAssetAssignmentService>();
            services.AddScoped<In_TrainingCourseService, TrainingCourseService>();
            services.AddScoped<In_TrainingEnrollmentService, TrainingEnrollmentService>();
            services.AddScoped<In_JobPostingService, JobPostingService>();
            services.AddScoped<In_CandidateApplicationService, CandidateApplicationService>();
            services.AddScoped<In_PerformanceReviewCycleService, PerformanceReviewCycleService>();
            services.AddScoped<In_PerformanceReviewService, PerformanceReviewService>();
            services.AddScoped<In_InternalAnnouncementService, InternalAnnouncementService>();
            services.AddScoped<In_HrmAuditLogService, HrmAuditLogService>();
            services.AddScoped<In_AttendancePeriodService, AttendancePeriodService>();
            services.AddScoped<In_AttendanceRequestService, AttendanceRequestService>();
            services.AddScoped<In_WorkRegimeService, WorkRegimeService>();
            services.AddScoped<In_EmployeeWorkRegimeService, EmployeeWorkRegimeService>();
            services.AddScoped<In_EmployeeLeaveBalanceService, EmployeeLeaveBalanceService>();
            services.AddScoped<In_EmployeeFamilyService, EmployeeFamilyService>();
            services.AddScoped<In_EmployeeBankAccountService, EmployeeBankAccountService>();
            services.AddScoped<In_EmployeeRequiredDocumentService, EmployeeRequiredDocumentService>();
            services.AddScoped<In_EmployeeProbationEvaluationService, EmployeeProbationEvaluationService>();
            // Thêm mới: Đăng ký bộ chuyển đổi máy chấm công (ZKTeco TCP 4370, nhập file CSV/TXT) và các dịch vụ máy chấm công, Wi-Fi nội bộ, QR.
            services.AddSingleton<In_AttendanceDeviceAdapter, ZKTecoTcpAttendanceDeviceAdapter>();
            services.AddSingleton<In_AttendanceDeviceAdapter, FileAttendanceDeviceAdapter>();
            services.AddScoped<In_AttendanceDeviceService, AttendanceDeviceService>();
            services.AddScoped<In_CompanyWifiRuleService, CompanyWifiRuleService>();
            services.AddScoped<In_QrAttendanceService, QrAttendanceService>();
#endif

#if CONTELLATION_CORE_CRM
            services.AddScoped<In_CrmCustomerService, CrmCustomerService>();
#endif
        }
    }
}
