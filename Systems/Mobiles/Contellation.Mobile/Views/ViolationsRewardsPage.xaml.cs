// Thêm mới: Code-behind màn hình Vi phạm & Khen thưởng Mobile.
using Contellation.Mobile.ViewModels;

namespace Contellation.Mobile.Views
{
    public partial class ViolationsRewardsPage : ContentPage
    {
        private readonly ViolationsRewardsViewModel _viewModel;

        public ViolationsRewardsPage(ViolationsRewardsViewModel viewModel)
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
