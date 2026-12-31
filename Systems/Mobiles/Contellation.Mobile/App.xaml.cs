// Thêm mới: Lớp Application điều phối chuyển đổi giữa LoginPage và AppShell khi đăng nhập/đăng xuất.
using Contellation.Mobile.ViewModels;
using Contellation.Mobile.Views;

namespace Contellation.Mobile
{
    public partial class App : Application
    {
        private readonly IServiceProvider _services;

        public App(IServiceProvider services)
        {
            InitializeComponent();
            _services = services;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(CreateLoginPage());
        }

        private Page CreateLoginPage()
        {
            LoginViewModel loginVm = _services.GetRequiredService<LoginViewModel>();
            LoginPage loginPage = new(loginVm);
            loginVm.LoginSucceeded += () =>
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (Windows.Count > 0)
                    {
                        Windows[0].Page = CreateMainShell();
                    }
                });
            };
            return loginPage;
        }

        private Page CreateMainShell()
        {
            ProfileViewModel profileVm = _services.GetRequiredService<ProfileViewModel>();
            profileVm.LoggedOut += () =>
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (Windows.Count > 0)
                    {
                        Windows[0].Page = CreateLoginPage();
                    }
                });
            };
            return _services.GetRequiredService<AppShell>();
        }
    }
}
