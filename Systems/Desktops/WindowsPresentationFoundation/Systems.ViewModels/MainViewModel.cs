// Thay đổi: Mở rộng MainViewModel để điều phối 2 màn hình 01.1 Login và 01.2 Main Shell & Dashboard theo Figma, đồng thời giữ nguyên toàn bộ thuộc tính/lệnh cũ để tương thích ngược.
using BLL.Interfaces;
using Contellation.Custom.Controls;
using Contellation.Custom.Extensions;
using Contellation.Custom.Extensions.Inputs;
using System.Windows;
using Systems.Interfaces;
using Systems.Windows;

namespace Systems.ViewModels
{
    /// <summary>
    /// ViewModel gốc của MainWindow: chuyển đổi giữa 01.1 Login và 01.2 Main Shell &amp; Dashboard.
    /// </summary>
    public class MainViewModel : DependencyObject, In_MainViewModel
    {
        public string Header
        {
            get => (string)GetValue(HeaderProperty);
            set => SetValue(HeaderProperty, value);
        }
        public static readonly DependencyProperty HeaderProperty =
            DependencyProperty.Register(nameof(Header), typeof(string),
                typeof(MainViewModel), new PropertyMetadata("Contellation HRM Desktop"));

        public int TypeGeneral
        {
            get => (int)GetValue(TypeGeneralProperty);
            set => SetValue(TypeGeneralProperty, value);
        }
        public static readonly DependencyProperty TypeGeneralProperty =
            DependencyProperty.Register(nameof(TypeGeneral), typeof(int),
                typeof(MainViewModel), new PropertyMetadata(0));

        public Dictionary<int, string> DataList
        {
            get => (Dictionary<int, string>)GetValue(DataListProperty);
            set => SetValue(DataListProperty, value);
        }
        public static readonly DependencyProperty DataListProperty =
            DependencyProperty.Register(nameof(DataList), typeof(Dictionary<int, string>),
                typeof(MainViewModel), new PropertyMetadata(new Dictionary<int, string>()));

        public In_Repository? RepositoryWapper
        {
            get => (In_Repository?)GetValue(RepositoryWrapperProperty);
            set => SetValue(RepositoryWrapperProperty, value);
        }
        public static readonly DependencyProperty RepositoryWrapperProperty =
            DependencyProperty.Register(nameof(RepositoryWapper), typeof(In_Repository),
                typeof(MainViewModel), new PropertyMetadata(default));

        public IRelayCommand SystemAutoCommand => (IRelayCommand)GetValue(SystemAutoCommandProperty);
        public static readonly DependencyProperty SystemAutoCommandProperty =
            DependencyProperty.Register(nameof(SystemAutoCommand), typeof(IRelayCommand),
                typeof(MainViewModel), new PropertyMetadata(null));

        public IRelayCommand LoginCommand => (IRelayCommand)GetValue(LoginCommandProperty);
        public static readonly DependencyProperty LoginCommandProperty =
            DependencyProperty.Register(nameof(LoginCommand), typeof(IRelayCommand),
                typeof(MainViewModel), new PropertyMetadata(null));

        public IRelayCommand CloseCmd => (IRelayCommand)GetValue(CloseCmdProperty);
        public static readonly DependencyProperty CloseCmdProperty =
            DependencyProperty.Register(nameof(CloseCmd), typeof(IRelayCommand),
                typeof(MainViewModel), new PropertyMetadata(null));

        public string WindowTitle
        {
            get => (string)GetValue(WindowTitleProperty);
            set => SetValue(WindowTitleProperty, value);
        }
        public static readonly DependencyProperty WindowTitleProperty =
            DependencyProperty.Register(nameof(WindowTitle), typeof(string),
                typeof(MainViewModel), new PropertyMetadata("Contellation Platform — Đăng nhập hệ thống (WPF)"));

        public bool IsAuthenticated
        {
            get => (bool)GetValue(IsAuthenticatedProperty);
            set => SetValue(IsAuthenticatedProperty, value);
        }
        public static readonly DependencyProperty IsAuthenticatedProperty =
            DependencyProperty.Register(nameof(IsAuthenticated), typeof(bool),
                typeof(MainViewModel), new PropertyMetadata(false));

        public In_LoginViewModel LoginViewModel { get; }
        public In_MainShellViewModel MainShellViewModel { get; }

        public MainViewModel(
            In_LoginViewModel loginViewModel,
            In_MainShellViewModel mainShellViewModel,
            In_Repository? repositoryWapper = null)
        {
            LoginViewModel = loginViewModel;
            MainShellViewModel = mainShellViewModel;
            SetCurrentValue(RepositoryWrapperProperty, repositoryWapper);

            LoginViewModel.LoginSucceeded += (_, _) => _ = OnLoginSucceededAsync();
            MainShellViewModel.LoggedOut += (_, _) => OnLoggedOut();

            SetCurrentValue(LoginCommandProperty, MainShellViewModel.LogoutCommand);
            SetCurrentValue(SystemAutoCommandProperty, new RelayCommand<object>(_ => { }));
        }

        private async Task OnLoginSucceededAsync()
        {
            IsAuthenticated = true;
            WindowTitle = "Contellation HRM Desktop — 01.2 Main Shell & Dashboard (Tổng quan HRM)";
            await MainShellViewModel.InitializeAsync();
        }

        private void OnLoggedOut()
        {
            IsAuthenticated = false;
            WindowTitle = "Contellation Platform — Đăng nhập hệ thống (WPF)";
        }

        protected void OnLogin(string? value = "")
        {
            try
            {
                TypeGeneral = 0;
                var dialog = new GeneralDialog() { DataContext = this };
                _ = Dialog.Show(dialog).Initialize<MainViewModel>(vm => vm.Result = nameof(MainViewModel)).GetResultAsync<string>();
            }
            catch
            {
                // Bỏ qua nếu dialog không mở được khi chưa có chủ sở hữu.
            }
        }

        public Action? CloseAction { get; set; }

        private string? _result;
        public string? Result
        {
            get => _result;
            set => _result = value;
        }

        private string? _message;
        public string? Message
        {
            get => _message;
            set => _message = value;
        }
    }
}
