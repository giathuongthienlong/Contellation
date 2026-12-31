// Thêm mới: Lớp nền ViewModel chung cho ứng dụng di động Contellation.Mobile (thuần .NET BCL, không cần thư viện MVVM ngoài).
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Contellation.Mobile.ViewModels
{
    /// <summary>
    /// Lớp nền ViewModel hỗ trợ <see cref="INotifyPropertyChanged"/>, trạng thái bận và thông báo phản hồi.
    /// </summary>
    public abstract class MobileViewModelBase : INotifyPropertyChanged
    {
        private bool _isBusy;
        private string _statusMessage = string.Empty;
        private bool _isError;

        public event PropertyChangedEventHandler? PropertyChanged;

        public bool IsBusy
        {
            get => _isBusy;
            protected set => SetProperty(ref _isBusy, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            protected set
            {
                if (SetProperty(ref _statusMessage, value))
                {
                    OnPropertyChanged(nameof(HasStatusMessage));
                }
            }
        }

        public bool HasStatusMessage => !string.IsNullOrWhiteSpace(_statusMessage);

        public bool IsError
        {
            get => _isError;
            protected set => SetProperty(ref _isError, value);
        }

        protected void SetStatus(string message, bool isError = false)
        {
            IsError = isError;
            StatusMessage = message;
        }

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return false;
            }

            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
