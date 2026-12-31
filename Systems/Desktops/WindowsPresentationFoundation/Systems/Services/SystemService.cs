// Thay đổi: Đăng ký cấu hình API, bộ lưu phiên JWT, HTTP client thuần BCL, bộ tổng hợp Dashboard và các ViewModel cho màn hình 01.1 & 01.2.
using Contellation.Custom.Controls;
using Contellation.Custom.Enums.Control;
using Contellation.Custom.Interfaces.Control;
using Microsoft.Extensions.DependencyInjection;
using Systems.Interfaces;
using Systems.ViewModels;
using Systems.ViewModels.Models;
using Systems.ViewModels.Services;

namespace Systems.Services
{
    /// <summary>
    /// Cấu hình DI cho tầng giao diện và dịch vụ HTTP của ứng dụng WPF Desktop.
    /// </summary>
    public static class SystemService
    {
        public static void ConfigureServices(this IServiceCollection services)
        {
            services.AddSingleton<In_HrmApiConfig>(_ => En_HrmApiConfig.LoadFromAppDirectory());
            services.AddSingleton<In_HrmSessionStore, HrmSessionStore>();
            services.AddSingleton<In_HrmApiClient, HrmApiClient>();
            services.AddSingleton<HrmDashboardAggregator>();
            // Thêm mới: Đăng ký dịch vụ mở Dialog Contellation.Custom cho 02.2 Hồ sơ chi tiết và 02.3 Lý lịch trích ngang.
            services.AddSingleton<In_HrmDialogService, HrmDialogService>();
            // Thêm mới: Cung cấp hộp thoại chọn nơi lưu tệp cho các ViewModel xuất dữ liệu.
            services.AddSingleton<In_FileDialogService, FileDialogService>();
            // Thêm mới: Đăng ký dịch vụ Toast từ Contellation.Custom cho toàn bộ ViewModel, hiện góc trên phải qua host MainToastHost.
            services.AddSingleton<In_ToastService>(_ => new ToastService
            {
                Token = "MainToastHost",
                Position = ToastPosition.TopRight
            });

            services.AddSingleton<In_LoginViewModel, LoginViewModel>();
            services.AddSingleton<In_DashboardViewModel, DashboardViewModel>();
            // Thêm mới: Đăng ký 7 ViewModel chức năng còn lại của trang 01 - Core HRM.
            services.AddSingleton<In_EmployeeListViewModel, EmployeeListViewModel>();
            services.AddSingleton<In_EmployeeDetailViewModel, EmployeeDetailViewModel>();
            services.AddSingleton<In_EmployeeResumeViewModel, EmployeeResumeViewModel>();
            services.AddSingleton<In_OrgChartViewModel, OrgChartViewModel>();
            services.AddSingleton<In_ShiftSetupViewModel, ShiftSetupViewModel>();
            services.AddSingleton<In_ScheduleAttendanceViewModel, ScheduleAttendanceViewModel>();
            services.AddSingleton<In_AttendanceRequestViewModel, AttendanceRequestViewModel>();
            // Thêm mới: Đăng ký ViewModel 03.4 Máy chấm công & Wi-Fi nội bộ và 03.5 Kiosk & QR chấm công.
            services.AddSingleton<In_AttendanceDevicesViewModel, AttendanceDevicesViewModel>();
            services.AddSingleton<In_AttendanceKioskQrViewModel, AttendanceKioskQrViewModel>();
            // Thêm mới: Đăng ký 8 ViewModel trang 02 - Operations (04.1–06.2).
            services.AddSingleton<In_TodoKanbanViewModel, TodoKanbanViewModel>();
            services.AddSingleton<In_PayrollVnViewModel, PayrollVnViewModel>();
            services.AddSingleton<In_KpiEvaluationViewModel, KpiEvaluationViewModel>();
            services.AddSingleton<In_ViolationsViewModel, ViolationsViewModel>();
            services.AddSingleton<In_RewardsViewModel, RewardsViewModel>();
            services.AddSingleton<In_ContractsAssetsTrainingViewModel, ContractsAssetsTrainingViewModel>();
            services.AddSingleton<In_PermissionsViewModel, PermissionsViewModel>();
            services.AddSingleton<In_InternalChatViewModel, InternalChatViewModel>();
            services.AddSingleton<In_MainShellViewModel, MainShellViewModel>();
            services.AddSingleton<In_MainViewModel, MainViewModel>();
        }
    }
}
