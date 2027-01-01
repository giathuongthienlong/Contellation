// Thêm mới: Code-behind màn hình Nhắn tin nội bộ Mobile kèm bộ đếm polling tự dừng khi rời trang.
using Contellation.Mobile.ViewModels;

namespace Contellation.Mobile.Views
{
    public partial class ChatPage : ContentPage
    {
        private readonly ChatViewModel _viewModel;
        private IDispatcherTimer? _pollTimer;

        public ChatPage(ChatViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            BindingContext = viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (_viewModel.IsListMode)
            {
                await _viewModel.LoadConversationsAsync();
            }

            StartPolling();
        }

        protected override void OnDisappearing()
        {
            StopPolling();
            base.OnDisappearing();
        }

        private void StartPolling()
        {
            if (_pollTimer != null)
            {
                return;
            }

            _pollTimer = Dispatcher.CreateTimer();
            _pollTimer.Interval = TimeSpan.FromSeconds(5);
            _pollTimer.Tick += async (_, _) => await _viewModel.PollRefreshAsync();
            _pollTimer.Start();
        }

        private void StopPolling()
        {
            if (_pollTimer != null)
            {
                _pollTimer.Stop();
                _pollTimer = null;
            }
        }
    }
}
