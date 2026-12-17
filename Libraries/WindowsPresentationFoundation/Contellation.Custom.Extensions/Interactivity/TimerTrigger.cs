using Contellation.Custom.Interfaces;
using System.Windows.Threading;

namespace Contellation.Custom.Extensions.Interactivity
{
    public class TimerTrigger : Events.Interactivity.EventTrigger
    {
        public double MillisecondsPerTick
        {
            get { return (double)this.GetValue(MillisecondsPerTickProperty); }
            set { this.SetValue(MillisecondsPerTickProperty, value); }
        }
        public static readonly DependencyProperty MillisecondsPerTickProperty = DependencyProperty.Register(nameof(MillisecondsPerTick), typeof(double),
            typeof(TimerTrigger), new FrameworkPropertyMetadata(1000.0));

        public int TotalTicks
        {
            get { return (int)this.GetValue(TotalTicksProperty); }
            set { this.SetValue(TotalTicksProperty, value); }
        }
        public static readonly DependencyProperty TotalTicksProperty = DependencyProperty.Register(nameof(TotalTicks), typeof(int),
            typeof(TimerTrigger), new FrameworkPropertyMetadata(-1));

        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): timer → _timer, eventArgs → _eventArgs. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private In_TickTimer _timer;
        private EventArgs _eventArgs;
        // Đổi tên trường private theo quy ước _camelCase (CODING_CONVENTIONS.md): tickCount, dispatcherTimer → _tickCount, _dispatcherTimer. Chỉ là private nên không ảnh hưởng API.
        private int _tickCount;

        public TimerTrigger() : this(new DispatcherTickTimer()) { }

        internal TimerTrigger(In_TickTimer timer)
        {
            _timer = timer;
        }

        protected override void OnEvent(EventArgs eventArgs)
        {
            this.StopTimer();

            _eventArgs = eventArgs;
            _tickCount = 0;

            this.StartTimer();
        }

        protected override void OnDetaching()
        {
            this.StopTimer();

            base.OnDetaching();
        }

        internal void StartTimer()
        {
            if (_timer != null)
            {
                _timer.Interval = TimeSpan.FromMilliseconds(this.MillisecondsPerTick);
                _timer.Tick += this.OnTimerTick;
                _timer.Start();
            }
        }

        internal void StopTimer()
        {
            if (_timer != null)
            {
                _timer.Stop();
                _timer.Tick -= this.OnTimerTick;
            }
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            if (this.TotalTicks > 0 && ++_tickCount >= this.TotalTicks)
            {
                this.StopTimer();
            }

            this.InvokeActions(_eventArgs);
        }

        internal class DispatcherTickTimer : In_TickTimer
        {
            private DispatcherTimer _dispatcherTimer;

            public DispatcherTickTimer()
            {
                _dispatcherTimer = new DispatcherTimer();
            }

            public event EventHandler Tick
            {
                add { _dispatcherTimer.Tick += value; }
                remove { _dispatcherTimer.Tick -= value; }
            }

            public TimeSpan Interval
            {
                get { return _dispatcherTimer.Interval; }
                set { _dispatcherTimer.Interval = value; }
            }

            public void Start()
            {
                _dispatcherTimer.Start();
            }

            public void Stop()
            {
                _dispatcherTimer.Stop();
            }
        }
    }
}
