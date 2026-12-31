// Thêm mới: Code-behind màn hình Chấm công Mobile.
using Contellation.Mobile.ViewModels;

namespace Contellation.Mobile.Views
{
    public partial class AttendancePage : ContentPage
    {
        private readonly AttendanceViewModel _viewModel;

        public AttendancePage(AttendanceViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            BindingContext = viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await _viewModel.LoadAsync();
        }
    }
}
