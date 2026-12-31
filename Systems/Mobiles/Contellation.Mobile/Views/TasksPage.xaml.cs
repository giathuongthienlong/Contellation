// Thêm mới: Code-behind màn hình Công việc Mobile.
using Contellation.Mobile.ViewModels;

namespace Contellation.Mobile.Views
{
    public partial class TasksPage : ContentPage
    {
        private readonly TasksViewModel _viewModel;

        public TasksPage(TasksViewModel viewModel)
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
