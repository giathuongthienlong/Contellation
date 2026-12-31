// Thêm mới: Interface ViewModel cho màn hình 03.5 Kiosk Chấm công & Mã QR chấm công xoay vòng (30 giây).
using System.Windows.Input;
using System.Windows.Media;

namespace Systems.Interfaces
{
    public interface In_AttendanceKioskQrViewModel
    {
        bool IsLoading { get; }
        ImageSource? CheckInQrImage { get; }
        string CheckInQrCodeText { get; }
        int CountdownSeconds { get; }
        string QrStatusText { get; }
        bool AutoRotateEnabled { get; set; }

        // Chấm công Kiosk cho tài khoản hiện tại hoặc nhân viên khác nhập tài khoản
        string KioskUsername { get; set; }
        string KioskPassword { get; set; }
        string KioskNote { get; set; }
        string LastPunchResult { get; }

        ICommand RotateQrNowCommand { get; }
        ICommand SelfCheckInCommand { get; }
        ICommand SelfCheckOutCommand { get; }
        ICommand KioskCheckInCommand { get; }
        ICommand KioskCheckOutCommand { get; }

        Task LoadAsync(CancellationToken ct = default);
        void StopTimer();
    }
}
