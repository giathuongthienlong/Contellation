using Contellation.Custom.Events.Control;
using System.ComponentModel;
using System.Windows.Controls;

namespace Contellation.Custom.Controls
{
    [DefaultEvent("ScrollChangedEvent")]
    public class DynamicScrollViewer : PassiveScrollViewer
    {
        /// <summary>Dùng style mặc định riêng của <see cref="DynamicScrollViewer"/> (Themes/Generic.xaml).</summary>
        static DynamicScrollViewer()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(DynamicScrollViewer), new FrameworkPropertyMetadata(typeof(DynamicScrollViewer)));
        }

        private readonly EventIdentifier _verticalIdentifier = new EventIdentifier();

        private readonly EventIdentifier _horizontalIdentifier = new EventIdentifier();

        private bool _scrollingVertically = false;
        public bool IsScrollingVertically
        {
            get { return (bool)GetValue(IsScrollingVerticallyProperty); }
            set { SetValue(IsScrollingVerticallyProperty, value); }
        }
        public static readonly DependencyProperty IsScrollingVerticallyProperty = DependencyProperty.Register(nameof(IsScrollingVertically), typeof(bool),
            typeof(DynamicScrollViewer), new PropertyMetadata(false, OnIsScrollingVerticallyChanged));

        private bool _scrollingHorizontally = false;
        public bool IsScrollingHorizontally
        {
            get { return (bool)GetValue(IsScrollingHorizontallyProperty); }
            set { SetValue(IsScrollingHorizontallyProperty, value); }
        }
        public static readonly DependencyProperty IsScrollingHorizontallyProperty = DependencyProperty.Register(nameof(IsScrollingHorizontally), typeof(bool),
            typeof(DynamicScrollViewer), new PropertyMetadata(false, OnIsScrollingHorizontallyChanged));

        private double _minimalChange = 40d;
        public double MinimalChange
        {
            get { return (double)GetValue(MinimalChangeProperty); }
            set { SetValue(MinimalChangeProperty, value); }
        }
        public static readonly DependencyProperty MinimalChangeProperty = DependencyProperty.Register(nameof(MinimalChange), typeof(double),
            typeof(DynamicScrollViewer), new PropertyMetadata(40d, OnMinimalChangeChanged));

        private int _timeout = 1200;
        public int Timeout
        {
            get { return (int)GetValue(TimeoutProperty); }
            set { SetValue(TimeoutProperty, value); }
        }
        public static readonly DependencyProperty TimeoutProperty = DependencyProperty.Register(nameof(Timeout), typeof(int),
            typeof(DynamicScrollViewer), new PropertyMetadata(1200, OnTimeoutChanged));

        protected override void OnScrollChanged(ScrollChangedEventArgs e)
        {
            base.OnScrollChanged(e);

            if (e.HorizontalChange > _minimalChange || e.HorizontalChange < -_minimalChange)
            {
                _ = UpdateHorizontalScrollingState();   // Sửa (quét quy ước): gọi không chờ (fire-and-forget) có chủ ý, ghi "_ =" để rõ ý và bỏ cảnh báo CS4014.
            }

            if (e.VerticalChange > _minimalChange || e.VerticalChange < -_minimalChange)
            {
                _ = UpdateVerticalScrollingState();   // Sửa (quét quy ước): gọi không chờ (fire-and-forget) có chủ ý, ghi "_ =" để rõ ý và bỏ cảnh báo CS4014.
            }
        }

        // Sửa (quét quy ước): CODING_CONVENTIONS không cho "async void" ngoài event handler (lỗi sẽ làm sập ứng dụng); hàm private này không phải handler nên đổi sang async Task.
        private async Task UpdateVerticalScrollingState()
        {
            /* 
             * TODO: Optimize
             * My main assumption here is that each scroll causes a new "event / thread" to be assigned.
             * If more than Timeout has passed since the last event, there is no interaction.
             * We pass this value to the ScrollBar and link it to IsMouseOver.
             * This way we have a dynamic scrollbar that responds to scroll / mouse over.
             */
            long currentEvent = _verticalIdentifier.GetNext();

            if (!_scrollingVertically) { SetCurrentValue(IsScrollingVerticallyProperty, true); }

            if (_timeout > -1) { await Task.Delay(_timeout < 10000 ? _timeout : 1000); }

            if (_verticalIdentifier.IsEqual(currentEvent) && _scrollingVertically) { SetCurrentValue(IsScrollingVerticallyProperty, false); }
        }

        // Sửa (quét quy ước): CODING_CONVENTIONS không cho "async void" ngoài event handler (lỗi sẽ làm sập ứng dụng); hàm private này không phải handler nên đổi sang async Task.
        private async Task UpdateHorizontalScrollingState()
        {
            /* 
             * TODO: Optimize 
             * My main assumption here is that each scroll causes a new "event / thread" to be assigned. 
             * If more than Timeout has passed since the last event, there is no interaction. 
             * We pass this value to the ScrollBar and link it to IsMouseOver. 
             * This way we have a dynamic scrollbar that responds to scroll / mouse over. 
             */
            long currentEvent = _horizontalIdentifier.GetNext();

            if (!_scrollingHorizontally) { SetCurrentValue(IsScrollingHorizontallyProperty, true); }

            await Task.Delay(Timeout < 10000 ? Timeout : 1000);

            if (_horizontalIdentifier.IsEqual(currentEvent) && _scrollingHorizontally) { SetCurrentValue(IsScrollingHorizontallyProperty, false); }
        }

        private static void OnIsScrollingVerticallyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not DynamicScrollViewer scroll) { return; }

            scroll._scrollingVertically = scroll.IsScrollingVertically;
        }

        private static void OnIsScrollingHorizontallyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not DynamicScrollViewer scroll) { return; }

            scroll._scrollingHorizontally = scroll.IsScrollingHorizontally;
        }

        private static void OnMinimalChangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not DynamicScrollViewer scroll) { return; }

            scroll._minimalChange = scroll.MinimalChange;
        }

        private static void OnTimeoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not DynamicScrollViewer scroll) { return; }

            scroll._timeout = scroll.Timeout;
        }
    }
}
