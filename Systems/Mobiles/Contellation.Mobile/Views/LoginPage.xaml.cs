// Thêm mới: Code-behind màn hình đăng nhập Contellation.Mobile.
using Contellation.Mobile.ViewModels;

namespace Contellation.Mobile.Views
{
    public partial class LoginPage : ContentPage
    {
        public LoginPage(LoginViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}
