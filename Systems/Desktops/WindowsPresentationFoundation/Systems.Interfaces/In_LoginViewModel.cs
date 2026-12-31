// Thêm mới: Giao diện ViewModel màn hình 01.1 Đăng nhập (Multi-Company & Module).
using Contellation.Custom.Extensions.Inputs;
using System.Collections.ObjectModel;
using System.Windows.Media;

namespace Systems.Interfaces
{
    /// <summary>
    /// Hợp đồng dữ liệu và lệnh cho màn hình 01.1 Login theo Figma.
    /// </summary>
    public interface In_LoginViewModel
    {
        string UsernameOrEmail { get; set; }
        string Password { get; set; }
        bool RememberMe { get; set; }
        bool IsLoading { get; set; }
        bool HasError { get; set; }
        string ErrorMessage { get; set; }
        string SubmitButtonText { get; }
        string ThemeToggleText { get; }
        string ApiBaseUrl { get; }

        ObservableCollection<In_CompanyOption> CompanyOptions { get; }
        In_CompanyOption? SelectedCompany { get; set; }

        // Xóa: Bỏ danh sách và phân hệ được chọn khỏi hợp đồng đăng nhập để đồng bộ với ViewModel.

        IRelayCommand LoginCommand { get; }
        // Xóa: Bỏ lệnh chọn phân hệ; menu chính đã có lệnh chuyển phân hệ riêng.
        IRelayCommand ToggleThemeCommand { get; }
        IRelayCommand ForgotPasswordCommand { get; }

        // Thêm mới: Chế độ đăng nhập bằng mã QR từ ứng dụng Mobile (A3) và chế độ chấm công nhanh Kiosk (A2).
        bool IsPasswordLoginMode { get; }
        bool IsQrLoginMode { get; }
        bool IsKioskMode { get; }
        ImageSource? QrLoginImage { get; }
        string QrLoginStatusText { get; }
        int QrLoginCountdownSeconds { get; }
        string KioskStatusText { get; }
        IRelayCommand SwitchToPasswordModeCommand { get; }
        IRelayCommand SwitchToQrModeCommand { get; }
        IRelayCommand SwitchToKioskModeCommand { get; }
        IRelayCommand RefreshQrLoginCommand { get; }
        IRelayCommand KioskCheckInCommand { get; }
        IRelayCommand KioskCheckOutCommand { get; }

        /// <summary>Sự kiện phát ra khi đăng nhập thành công để chuyển sang Main Shell 01.2.</summary>
        event EventHandler? LoginSucceeded;
    }
}
