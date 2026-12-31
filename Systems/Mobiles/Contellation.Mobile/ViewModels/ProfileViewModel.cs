// Thêm mới: ViewModel màn hình Cá nhân hiển thị thông tin nhân sự, số ngày phép năm còn lại và số ngày công đã chấm.
using Contellation.Custom.Enums.Control;
using Contellation.Custom.Maui.Themes;
using Contellation.Mobile.Services;
using DTO.HRM;
using System.Windows.Input;

namespace Contellation.Mobile.ViewModels
{
    /// <summary>
    /// Quản lý thông tin cá nhân, số ngày phép năm còn lại và tổng hợp ngày công trong tháng.
    /// </summary>
    public sealed class ProfileViewModel : MobileViewModelBase
    {
        private readonly MobileHrmApiClient _api;
        private readonly MobileSessionStore _session;
        private En_MobileAttendanceSummary _summary = new();

        public ProfileViewModel(MobileHrmApiClient api, MobileSessionStore session)
        {
            _api = api;
            _session = session;

            RefreshCommand = new Command(async () => await LoadAsync());
            ToggleThemeCommand = new Command(ToggleTheme);
            LogoutCommand = new Command(Logout);
        }

        public En_MobileAttendanceSummary Summary
        {
            get => _summary;
            private set
            {
                if (SetProperty(ref _summary, value))
                {
                    OnPropertyChanged(nameof(RemainingLeaveText));
                    OnPropertyChanged(nameof(AttendedDaysText));
                    OnPropertyChanged(nameof(TodayCheckInText));
                }
            }
        }

        public string RemainingLeaveText => $"{Summary.RemainingAnnualLeaveDays:0.#} ngày";
        public string AttendedDaysText => $"{Summary.AttendedWorkDaysThisMonth:0.#} công";
        public string TodayCheckInText =>
            $"{Summary.TodayStatus} (Vào: {(Summary.TodayCheckInTime.HasValue ? Summary.TodayCheckInTime.Value.ToString("HH:mm") : "--:--")} • Ra: {(Summary.TodayCheckOutTime.HasValue ? Summary.TodayCheckOutTime.Value.ToString("HH:mm") : "--:--")})";

        public string ThemeButtonText => ThemeManager.CurrentTheme == ApplicationTheme.Dark
            ? "Đổi sang giao diện Sáng"
            : "Đổi sang giao diện Tối";

        public ICommand RefreshCommand { get; }
        public ICommand ToggleThemeCommand { get; }
        public ICommand LogoutCommand { get; }

        /// <summary>Sự kiện báo cho App quay về màn hình Đăng nhập.</summary>
        public event Action? LoggedOut;

        public async Task LoadAsync()
        {
            if (IsBusy)
            {
                return;
            }

            try
            {
                IsBusy = true;
                Summary = await _api.GetMySummaryAsync();
                SetStatus(string.Empty);
            }
            catch (Exception ex)
            {
                SetStatus($"Không tải được hồ sơ cá nhân: {ex.Message}", isError: true);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void ToggleTheme()
        {
            ApplicationTheme next = ThemeManager.CurrentTheme == ApplicationTheme.Dark
                ? ApplicationTheme.Light
                : ApplicationTheme.Dark;
            ThemeManager.Apply(next);
            OnPropertyChanged(nameof(ThemeButtonText));
        }

        private void Logout()
        {
            _session.Clear();
            LoggedOut?.Invoke();
        }
    }
}
