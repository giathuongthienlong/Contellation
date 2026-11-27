using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Contellation.General
{
    public class OnChanged : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        /* ================== DEBOUNCE SUPPORT ================== */
        private readonly Dictionary<string, CancellationTokenSource> _debounceCts = new Dictionary<string, CancellationTokenSource>();
        private readonly object _debounceLock = new object();

        #region Debounce Core

        /// <summary>
        /// Hủy bỏ debounce cho một key cụ thể. 
        /// Nếu có một hành động debounce đang chờ thực thi, nó sẽ bị hủy bỏ.
        /// </summary>
        /// <param name="key"></param>
        private void CancelDebounce(string key)
        {
            lock (_debounceLock)
            {
                if (_debounceCts.TryGetValue(key, out var cts))
                {
                    cts.Cancel();
                    cts.Dispose();
                    _debounceCts.Remove(key);
                }
            }
        }

        /// <summary>
        /// Dọn dẹp CancellationTokenSource cho một key cụ thể.
        /// </summary>
        /// <param name="key"></param>
        private void CleanupCts(string key)
        {
            lock (_debounceLock)
            {
                if (_debounceCts.TryGetValue(key, out var cts))
                {
                    cts.Dispose();
                    _debounceCts.Remove(key);
                }
            }
        }

        #endregion

        #region SetPropertyWithDebounce

        /// <summary>
        /// Set Property + Debounce (Phiên bản khuyến nghị)
        /// </summary>
        protected void SetPropertyWithDebounce<T>(ref T field, T value, Action<T> debounceAction,
            int delayMs = 600, [CallerMemberName] string propertyName = null, string debounceKey = null)
        {
            if (!SetProperty(ref field, value, propertyName))
                return;

            string key = debounceKey ?? propertyName ?? "Default";

            DebounceAction(key, () => debounceAction?.Invoke(value), delayMs);
        }

        /// <summary>
        /// Set Property + Debounce Async
        /// </summary>
        protected void SetPropertyWithDebounceAsync<T>(ref T field, T value, Func<T, Task> debounceActionAsync,
            int delayMs = 600, [CallerMemberName] string propertyName = null, string debounceKey = null)
        {
            if (!SetProperty(ref field, value, propertyName))
                return;

            string key = debounceKey ?? propertyName ?? "Default";

            DebounceActionAsync(key, () => debounceActionAsync?.Invoke(value) ?? Task.CompletedTask, delayMs);
        }

        #endregion

        #region Debounce Actions

        /// <summary>
        /// Thực thi hành động sau khi dừng nhập (Debounce)
        /// </summary>
        protected async void DebounceAction(string key, Action action, int delayMs = 600)
        {
            CancelDebounce(key);

            var cts = new CancellationTokenSource();
            lock (_debounceLock)
            {
                _debounceCts[key] = cts;
            }

            try
            {
                await Task.Delay(delayMs, cts.Token);
                action?.Invoke();
            }
            catch (TaskCanceledException)
            {
                // Bị hủy vì người dùng tiếp tục gõ
            }
            finally
            {
                CleanupCts(key);
            }
        }

        /// <summary>
        /// Thực thi hành động async sau khi dừng nhập
        /// </summary>
        protected async void DebounceActionAsync(string key, Func<Task> actionAsync, int delayMs = 600)
        {
            CancelDebounce(key);

            var cts = new CancellationTokenSource();
            lock (_debounceLock)
            {
                _debounceCts[key] = cts;
            }

            try
            {
                await Task.Delay(delayMs, cts.Token);
                await (actionAsync?.Invoke() ?? Task.CompletedTask);
            }
            catch (TaskCanceledException)
            {
                // Bị hủy
            }
            finally
            {
                CleanupCts(key);
            }
        }

        #endregion


        // ================== Các hàm INotifyPropertyChanged gốc ==================

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value)) { return false; }

            field = value;
            RaisePropertyChanged(propertyName);
            return true;
        }

        protected void RaisePropertyChanged([CallerMemberName] string propertyName = null)
        {
            OnPropertyChanged(new PropertyChangedEventArgs(propertyName));
        }

        protected virtual void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        // Giải phóng tài nguyên khi đóng ViewModel
        public virtual void Cleanup()
        {
            lock (_debounceLock)
            {
                foreach (var cts in _debounceCts.Values)
                {
                    cts.Cancel();
                    cts.Dispose();
                }
                _debounceCts.Clear();
            }
        }
    }
}
