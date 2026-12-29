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

        In_DashboardViewModel Dashboard { get; }

        IRelayCommand SelectModuleCommand { get; }
        IRelayCommand SelectMenuCommand { get; }
        IRelayCommand ToggleThemeCommand { get; }
        IRelayCommand LogoutCommand { get; }

        /// <summary>Sự kiện phát ra sau khi đăng xuất để quay về màn hình 01.1 Login.</summary>
        event EventHandler? LoggedOut;

        /// <summary>Khởi tạo ngữ cảnh sau đăng nhập: tải công ty, phân hệ, cây menu và Dashboard.</summary>
        Task InitializeAsync(CancellationToken ct = default);
    }
}
