namespace Contellation.Custom.Controls.Bars.Snack
{
    public class SnackbarPresenter : System.Windows.Controls.ContentPresenter
    {
        [System.Diagnostics.CodeAnalysis.SuppressMessage("WpfAnalyzers.DependencyProperty", "WPF0012:CLR property type should match registered type",
            Justification = "seems harmless")]
        public new Snackbar? Content
        {
            get { return (Snackbar?)GetValue(ContentProperty); }
            protected set { SetValue(ContentProperty, value); }
        }

        /* Sửa (rà soát controls) — 3 lỗi của bản cũ:
           1. Unloaded gọi Dispose() CancellationTokenSource mà không tạo lại → nạp lại (đổi tab/trang) rồi hiện snackbar
              ném ObjectDisposedException; Content cũ còn giữ nên AddToQue không bao giờ chạy lại hàng đợi.
           2. "TODO: Fix detached process": bấm nút đóng (HideCurrent) làm vòng lặp hàng đợi dừng hẳn → các snackbar còn lại
              bị kẹt tới khi có snackbar mới. Nay đóng cái hiện tại thì tự chuyển sang cái kế tiếp.
           3. ImmediatelyDisplay chạy song song với vòng lặp → hai snackbar tranh nhau Content. Nay chèn lên đầu hàng đợi.
           API public/protected giữ nguyên. */
        public SnackbarPresenter()
        {
            Unloaded += static (sender, _) => ((SnackbarPresenter)sender).OnUnloaded();
            // Thêm: nạp lại thì chạy tiếp hàng đợi còn dở.
            Loaded += static (sender, _) => ((SnackbarPresenter)sender).OnLoaded();
        }

        protected Queue<Snackbar> Queue { get; } = new();

        protected CancellationTokenSource CancellationTokenSource { get; set; } = new();

        // Huỷ riêng snackbar đang hiện (nút đóng / ImmediatelyDisplay) mà không dừng cả hàng đợi.
        private CancellationTokenSource _currentCts = new();
        private bool _isRunning;

        protected virtual void OnUnloaded()
        {
            CancellationTokenSource.Cancel();
            _currentCts.Cancel();
        }

        // Thêm: tạo lại token (bản cũ để token đã Dispose) và chạy tiếp các snackbar còn trong hàng đợi.
        protected virtual void OnLoaded()
        {
            if (CancellationTokenSource.IsCancellationRequested) { ResetCancellationTokenSource(); }
            if (!_isRunning && Queue.Count > 0) { _ = ShowQueuedSnackbars(); }
        }

        protected void ResetCancellationTokenSource()
        {
            CancellationTokenSource.Dispose();
            CancellationTokenSource = new CancellationTokenSource();
        }

        /// <summary>Thêm snackbar vào hàng đợi; hiện lần lượt, mỗi cái trong <see cref="Snackbar.Timeout"/>.</summary>
        public virtual void AddToQue(Snackbar snackbar)
        {
            Queue.Enqueue(snackbar);
            if (!_isRunning && !CancellationTokenSource.IsCancellationRequested) { _ = ShowQueuedSnackbars(); }
        }

        /// <summary>Hiện ngay snackbar (đẩy cái đang hiện đi, các cái đang chờ vẫn giữ thứ tự).</summary>
        public virtual async Task ImmediatelyDisplay(Snackbar snackbar)
        {
            var rest = Queue.ToArray();
            Queue.Clear();
            Queue.Enqueue(snackbar);
            foreach (var item in rest) { Queue.Enqueue(item); }

            if (_isRunning) { await HideCurrent(); }
            else if (!CancellationTokenSource.IsCancellationRequested) { _ = ShowQueuedSnackbars(); }
        }

        /// <summary>Ẩn snackbar đang hiện; cái kế tiếp trong hàng đợi (nếu có) sẽ hiện sau đó.</summary>
        public virtual async Task HideCurrent()
        {
            if (Content is null) { return; }

            _currentCts.Cancel();
            // Chờ hiệu ứng ẩn (HidSnackbar đợi 300 ms) để giữ hành vi "await xong là đã ẩn" của bản cũ.
            await Task.Delay(HideDelay);
        }

        /// <summary>
        /// Thêm: tạo và hiện snackbar bằng một dòng — <c>presenter.Show("Đã lưu", "Dữ liệu đã được lưu", "fa:CircleCheck")</c>.
        /// </summary>
        public Snackbar Show(object? title, object? content = null, string? icon = null, TimeSpan? timeout = null, bool immediately = false)
        {
            var snackbar = new Snackbar(this) { Title = title, Content = content, Icon = icon };
            if (timeout.HasValue) { snackbar.Timeout = timeout.Value; }
            snackbar.Show(immediately);
            return snackbar;
        }

        private const int HideDelay = 300;

        private async Task ShowQueuedSnackbars()
        {
            _isRunning = true;
            try
            {
                while (Queue.Count > 0 && !CancellationTokenSource.IsCancellationRequested)
                {
                    await ShowSnackbar(Queue.Dequeue());
                }
            }
            finally { _isRunning = false; }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("WpfAnalyzers.DependencyProperty", "WPF0041:Set mutable dependency properties using SetCurrentValue",
            Justification = "SetCurrentValue(ContentProperty, ...) will not work")]
        private async Task ShowSnackbar(Snackbar snackbar)
        {
            _currentCts.Dispose();
            _currentCts = new CancellationTokenSource();

            Content = snackbar;
            snackbar.SetCurrentValue(Snackbar.IsShownProperty, true);

            using var linked = CancellationTokenSource.CreateLinkedTokenSource(_currentCts.Token, CancellationTokenSource.Token);
            try { await Task.Delay(snackbar.Timeout, linked.Token); }
            catch (OperationCanceledException) { /* đóng sớm (nút đóng / unload) → vẫn ẩn bên dưới để Content không bị kẹt */ }

            await HidSnackbar(snackbar);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("WpfAnalyzers.DependencyProperty", "WPF0041:Set mutable dependency properties using SetCurrentValue",
            Justification = "SetCurrentValue(ContentProperty, ...) will not work")]
        private async Task HidSnackbar(Snackbar snackbar)
        {
            snackbar.SetCurrentValue(Snackbar.IsShownProperty, false);

            await Task.Delay(HideDelay);

            // Chỉ xoá nếu vẫn là snackbar này (tránh xoá nhầm cái mới vừa được gán).
            if (ReferenceEquals(Content, snackbar)) { Content = null; }
        }
    }
}
