using Contellation.Custom.Enums.Control;
using Microsoft.Win32;
using System.ComponentModel;
using System.IO;
using System.Security;
using System.Windows;
using System.Windows.Threading;

namespace Contellation.Custom.Themes
{
    // Thêm (pt56u): phần "Theo Windows" (ThemeMode.FollowWindows) của ThemeManager, tách file theo quy ước "Lớp.PhầnViệc.cs".
    // Chỉ dùng API có sẵn của .NET/WPF (Registry, SystemEvents, SystemParameters) - không thêm thư viện ngoài.
    public static partial class ThemeManager
    {
        // Khoá registry nơi Windows 10/11 lưu "Choose your default app mode" (1 = Light, 0 = Dark).
        private const string PersonalizeKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        private const string AppsUseLightThemeValue = "AppsUseLightTheme";

        // Đang đăng ký SystemEvents/SystemParameters hay chưa - để không đăng ký hai lần và huỷ đúng khi rời chế độ.
        private static bool _isWatchingSystem;

        // 1 khi đã xếp một lần làm mới lên Dispatcher; Windows thường bắn nhiều sự kiện liên tiếp khi đổi chủ đề nên gộp lại.
        // Kiểu int để dùng Interlocked vì SystemEvents gọi handler trên luồng riêng của nó.
        private static int _isRefreshPending;

        /// <summary>
        /// Chủ đề Windows đang dùng: <see cref="ApplicationTheme.HighContrast"/> nếu bật tương phản cao,
        /// ngược lại Light/Dark theo cài đặt "Choose your default app mode" (registry <c>AppsUseLightTheme</c>).
        /// </summary>
        /// <remarks>Windows cũ không có giá trị registry này (hoặc không đọc được) thì coi là Light.</remarks>
        public static ApplicationTheme GetSystemTheme()
        {
            if (SystemParameters.HighContrast) { return ApplicationTheme.HighContrast; }

            return IsSystemAppsLightTheme() ? ApplicationTheme.Light : ApplicationTheme.Dark;
        }

        // Đọc AppsUseLightTheme; mọi lỗi truy cập registry đều quay về Light thay vì làm hỏng việc đổi chủ đề.
        private static bool IsSystemAppsLightTheme()
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(PersonalizeKeyPath);
                if (key?.GetValue(AppsUseLightThemeValue) is int value) { return value != 0; }
            }
            catch (SecurityException) { }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }

            return true;
        }

        // Bật theo dõi khi đang FollowWindows (đổi Light/Dark/tương phản cao) hoặc đang HighContrast (Windows đổi bảng màu tương phản cao
        // thì SystemColors đổi nhưng dictionary HighContrast chỉ đọc SystemColors lúc nạp, nên phải nạp lại). Ngoài hai trường hợp đó thì huỷ đăng ký.
        private static void UpdateSystemWatching()
        {
            bool isNeeded = CurrentMode == ThemeMode.FollowWindows || CurrentTheme == ApplicationTheme.HighContrast;

            if (isNeeded == _isWatchingSystem) { return; }

            if (isNeeded)
            {
                // UserPreferenceChanged = WM_SETTINGCHANGE/WM_SYSCOLORCHANGE do SystemEvents nhận và phân loại; đổi AppsUseLightTheme
                // ("ImmersiveColorSet") đến dưới dạng Category = General.
                SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
                // Bật/tắt tương phản cao: WPF cập nhật SystemParameters.HighContrast và báo qua StaticPropertyChanged.
                SystemParameters.StaticPropertyChanged += OnSystemParametersChanged;
            }
            else
            {
                SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
                SystemParameters.StaticPropertyChanged -= OnSystemParametersChanged;
            }

            _isWatchingSystem = isNeeded;
        }

        private static void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            // Chỉ các nhóm có thể đổi chủ đề/bảng màu; bỏ qua Mouse, Keyboard, Locale, ... để không nạp lại dictionary vô ích.
            if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color
                or UserPreferenceCategory.VisualStyle or UserPreferenceCategory.Accessibility)
            {
                ScheduleSystemRefresh();
            }
        }

        private static void OnSystemParametersChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(SystemParameters.HighContrast)) { ScheduleSystemRefresh(); }
        }

        // Chuyển về luồng UI (SystemEvents chạy trên luồng riêng) và gộp nhiều sự kiện liên tiếp thành một lần làm mới.
        private static void ScheduleSystemRefresh()
        {
            Application? application = Application.Current;
            if (application is null) { return; }

            if (Interlocked.Exchange(ref _isRefreshPending, 1) == 1) { return; }

            application.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(RefreshFromSystem));
        }

        private static void RefreshFromSystem()
        {
            Interlocked.Exchange(ref _isRefreshPending, 0);

            ResourceDictionary? resources = _targetResources ?? Application.Current?.Resources;
            if (resources is null) { return; }

            if (CurrentMode == ThemeMode.FollowWindows)
            {
                ApplicationTheme systemTheme = GetSystemTheme();
                // Nạp lại cả khi chủ đề không đổi nhưng đang HighContrast: bảng màu tương phản cao có thể vừa đổi (ví dụ Night sky → Desert).
                if (systemTheme != CurrentTheme || systemTheme == ApplicationTheme.HighContrast)
                {
                    ApplyCore(resources, systemTheme);
                }
            }
            else if (CurrentTheme == ApplicationTheme.HighContrast)
            {
                ApplyCore(resources, ApplicationTheme.HighContrast);
            }
        }
    }
}
