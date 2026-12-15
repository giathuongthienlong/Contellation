using System.Windows.Controls;
using System.Windows.Threading;

namespace Contellation.Custom.Controls
{
    public class FlipClock : Control
    {
        private readonly DispatcherTimer _dispatcherTimer;

        private bool _isDisposed;

        public List<int> NumberList
        {
            get { return (List<int>)GetValue(NumberListProperty); }
            set { SetValue(NumberListProperty, value); }
        }
        public static readonly DependencyProperty NumberListProperty = DependencyProperty.Register(nameof(NumberList), typeof(List<int>),
            typeof(FlipClock), new PropertyMetadata(new List<int> { 0, 0, 0, 0, 0, 0 }));

        public DateTime DisplayTime
        {
            get { return (DateTime)GetValue(DisplayTimeProperty); }
            set { SetValue(DisplayTimeProperty, value); }
        }
        public static readonly DependencyProperty DisplayTimeProperty = DependencyProperty.Register(nameof(DisplayTime), typeof(DateTime),
            typeof(FlipClock), new PropertyMetadata(default(DateTime), OnDisplayTimeChanged));

        private static void OnDisplayTimeChanged(DependencyObject s, DependencyPropertyChangedEventArgs e)
        {
            var ctl = (FlipClock)s;
            var v = (DateTime)e.NewValue;

            ctl.NumberList = new List<int>
            {
                v.Hour / 10,
                v.Hour % 10,
                v.Minute / 10,
                v.Minute % 10,
                v.Second / 10,
                v.Second % 10
            };
        }

        // Thêm DefaultStyleKey để style/template của FlipClock được áp từ theme (thiếu thì control không có template, không hiển thị gì).
        static FlipClock()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FlipClock), new FrameworkPropertyMetadata(typeof(FlipClock)));
        }

        public FlipClock()
        {
            _dispatcherTimer = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromMilliseconds(200)
            };

            IsVisibleChanged += FlipClock_IsVisibleChanged;
        }

        // Bỏ finalizer "~FlipClock() => Dispose()": finalizer chạy trên luồng GC, gọi DispatcherTimer.Stop() từ luồng khác
        // sẽ ném InvalidOperationException và làm sập ứng dụng. Timer đã dừng khi control bị ẩn (IsVisibleChanged).

        public void Dispose()
        {
            if (_isDisposed) return;

            IsVisibleChanged -= FlipClock_IsVisibleChanged;
            _dispatcherTimer.Stop();
            _isDisposed = true;

            GC.SuppressFinalize(this);
        }

        private void FlipClock_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (IsVisible)
            {
                _dispatcherTimer.Tick += DispatcherTimer_Tick;
                _dispatcherTimer.Start();
            }
            else
            {
                _dispatcherTimer.Stop();
                _dispatcherTimer.Tick -= DispatcherTimer_Tick;
            }
        }

        private void DispatcherTimer_Tick(object sender, EventArgs e) => DisplayTime = DateTime.Now;
    }
}
