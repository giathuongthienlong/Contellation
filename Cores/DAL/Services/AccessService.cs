// Thay đổi: Đăng ký đầy đủ các Repository lõi (UM, CompanyModule, MenuAuthorization) và phân luồng có điều kiện cho HRM/CRM theo cờ Shared Project.
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.UM;
using DAL.UM;
using Microsoft.Extensions.DependencyInjection;
#if CONTELLATION_CORE_HRM
using DAL.HRM;
using DAL.Interfaces.HRM;
#endif
#if CONTELLATION_CORE_CRM
using DAL.CRM;
using DAL.Interfaces.CRM;
#endif

namespace DAL.Services
{
    /// <summary>
    /// Provides extension methods for configuring access-related services in the dependency injection container.
    /// </summary>
    public static class AccessService
    {
        public static void ConfigureServices(this IServiceCollection services)
        {
            services.AddSingleton<In_HrmDbContext, HrmDbContext>();
            services.AddScoped<In_UserManagementRepository, UserManagementRepository>();
            services.AddScoped<In_CompanyModuleRepository, CompanyModuleRepository>();
            services.AddScoped<In_MenuAuthorizationRepository, MenuAuthorizationRepository>();

#if CONTELLATION_CORE_HRM
            services.AddScoped<In_EmployeeRepository, EmployeeRepository>();
            services.AddScoped<In_ShiftAttendanceRepository, ShiftAttendanceRepository>();
            services.AddScoped<In_TodoTaskRepository, TodoTaskRepository>();
            services.AddScoped<In_PayrollKpiRepository, PayrollKpiRepository>();
            services.AddScoped<In_ChatRepository, ChatRepository>();
            services.AddScoped<In_ViolationTypeRepository, ViolationTypeRepository>();
            services.AddScoped<In_EmployeeViolationRepository, EmployeeViolationRepository>();
            services.AddScoped<In_EmployeeViolationEvidenceRepository, EmployeeViolationEvidenceRepository>();
            services.AddScoped<In_EmployeeViolationAppealRepository, EmployeeViolationAppealRepository>();
            services.AddScoped<In_RewardTypeRepository, RewardTypeRepository>();
            services.AddScoped<In_EmployeeRewardRepository, EmployeeRewardRepository>();
            services.AddScoped<In_EmploymentContractRepository, EmploymentContractRepository>();
            services.AddScoped<In_CompanyAssetRepository, CompanyAssetRepository>();
            services.AddScoped<In_EmployeeAssetAssignmentRepository, EmployeeAssetAssignmentRepository>();
            services.AddScoped<In_TrainingCourseRepository, TrainingCourseRepository>();
            services.AddScoped<In_TrainingEnrollmentRepository, TrainingEnrollmentRepository>();
            services.AddScoped<In_JobPostingRepository, JobPostingRepository>();
            services.AddScoped<In_CandidateApplicationRepository, CandidateApplicationRepository>();
            services.AddScoped<In_PerformanceReviewCycleRepository, PerformanceReviewCycleRepository>();
            services.AddScoped<In_PerformanceReviewRepository, PerformanceReviewRepository>();
            services.AddScoped<In_InternalAnnouncementRepository, InternalAnnouncementRepository>();
            services.AddScoped<In_HrmAuditLogRepository, HrmAuditLogRepository>();
            services.AddScoped<In_AttendancePeriodRepository, AttendancePeriodRepository>();
            services.AddScoped<In_AttendanceRequestRepository, AttendanceRequestRepository>();
            services.AddScoped<In_WorkRegimeRepository, WorkRegimeRepository>();
            services.AddScoped<In_EmployeeWorkRegimeRepository, EmployeeWorkRegimeRepository>();
            services.AddScoped<In_EmployeeLeaveBalanceRepository, EmployeeLeaveBalanceRepository>();
            services.AddScoped<In_EmployeeFamilyRepository, EmployeeFamilyRepository>();
            services.AddScoped<In_EmployeeBankAccountRepository, EmployeeBankAccountRepository>();
            services.AddScoped<In_EmployeeRequiredDocumentRepository, EmployeeRequiredDocumentRepository>();
            services.AddScoped<In_EmployeeProbationEvaluationRepository, EmployeeProbationEvaluationRepository>();
            // Thêm mới: Đăng ký Repository máy chấm công, ánh xạ nhân sự, lịch sử nhập, Wi-Fi nội bộ và phiên QR.
            services.AddScoped<In_AttendanceDeviceRepository, AttendanceDeviceRepository>();
            services.AddScoped<In_AttendanceDeviceUserMapRepository, AttendanceDeviceUserMapRepository>();
            services.AddScoped<In_AttendanceImportLogRepository, AttendanceImportLogRepository>();
            services.AddScoped<In_AttendanceRawPunchRepository, AttendanceRawPunchRepository>();
            services.AddScoped<In_CompanyWifiRuleRepository, CompanyWifiRuleRepository>();
            services.AddScoped<In_QrSessionTokenRepository, QrSessionTokenRepository>();
#endif

#if CONTELLATION_CORE_CRM
            services.AddScoped<In_CrmCustomerRepository, CrmCustomerRepository>();
#endif
        }
    }
}
