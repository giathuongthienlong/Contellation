using Systems.Interfaces.Enums;
// Thêm mới: Giao diện ViewModel khung chính 01.2 Main Shell (Sidebar, chuyển công ty, chuyển module, đăng xuất).
using Contellation.Custom.Extensions.Inputs;
using System.Collections.ObjectModel;

namespace Systems.Interfaces
{
    /// <summary>
    /// Hợp đồng dữ liệu và lệnh cho khung chính 01.2 Main Shell & Dashboard.
    /// </summary>
    public interface In_MainShellViewModel
    {
        bool IsBusy { get; set; }
        bool HasShellError { get; set; }
        string ShellErrorMessage { get; set; }
        string BreadcrumbText { get; set; }
        string CurrentUserDisplayText { get; set; }
        string UserInitials { get; set; }
        string ThemeToggleText { get; }
        bool IsDashboardSelected { get; set; }

        ObservableCollection<In_ModuleOption> Modules { get; }
        In_ModuleOption? SelectedModule { get; set; }

        ObservableCollection<In_CompanyOption> Companies { get; }
        In_CompanyOption? SelectedCompany { get; set; }

        ObservableCollection<In_SidebarSection> SidebarSections { get; }
        In_SidebarNavItem? SelectedMenuItem { get; set; }

        // Thêm mới: Định danh màn hình đang mở và 7 ViewModel chức năng của trang 01 - Core HRM.
        E_HrmScreenKey ActiveScreen { get; }
        In_DashboardViewModel Dashboard { get; }
        In_EmployeeListViewModel EmployeeList { get; }
        In_EmployeeDetailViewModel EmployeeDetail { get; }
        In_EmployeeResumeViewModel EmployeeResume { get; }
        In_OrgChartViewModel OrgChart { get; }
        In_ShiftSetupViewModel ShiftSetup { get; }
        In_ScheduleAttendanceViewModel ScheduleAttendance { get; }
        In_AttendanceRequestViewModel AttendanceRequests { get; }
        // Thêm mới: ViewModel 03.4 Máy chấm công & Wi-Fi và 03.5 Kiosk & QR chấm công.
        In_AttendanceDevicesViewModel AttendanceDevices { get; }
        In_AttendanceKioskQrViewModel AttendanceKioskQr { get; }
        // Thêm mới: 8 ViewModel chức năng của trang 02 - Operations (04.1–06.2).
        In_TodoKanbanViewModel TodoKanban { get; }
        In_PayrollVnViewModel PayrollVn { get; }
        In_KpiEvaluationViewModel KpiEvaluation { get; }
        In_ViolationsViewModel Violations { get; }
        In_RewardsViewModel Rewards { get; }
        In_ContractsAssetsTrainingViewModel ContractsAssetsTraining { get; }
        In_PermissionsViewModel Permissions { get; }
        In_InternalChatViewModel InternalChat { get; }

        IRelayCommand SelectModuleCommand { get; }
        IRelayCommand SelectMenuCommand { get; }
        IRelayCommand ToggleThemeCommand { get; }
        // Thêm mới: Lệnh ẩn/hiện thanh menu trái.
        IRelayCommand ToggleSidebarCommand { get; }
        /// <summary>True khi thanh menu trái đang thu gọn.</summary>
        bool IsSidebarCollapsed { get; set; }
        /// <summary>Độ rộng thanh menu trái theo trạng thái ẩn/hiện.</summary>
        double SidebarWidth { get; }
        /// <summary>True khi thanh menu trái đang mở rộng.</summary>
        bool IsSidebarExpanded { get; }
        /// <summary>Ký hiệu nút ẩn/hiện menu trái.</summary>
        string SidebarToggleText { get; }
        IRelayCommand LogoutCommand { get; }

        /// <summary>Sự kiện phát ra sau khi đăng xuất để quay về màn hình 01.1 Login.</summary>
        event EventHandler? LoggedOut;

        /// <summary>Khởi tạo ngữ cảnh sau đăng nhập: tải công ty, phân hệ, cây menu và Dashboard.</summary>
        Task InitializeAsync(CancellationToken ct = default);
    }
}
