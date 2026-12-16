using Contellation.Custom.Controls.Loadings.Normal.Indicator;
using Contellation.Custom.Enums;
using System.Windows.Controls;

namespace Contellation.Custom.Controls
{
    [TemplatePart(Name = TemplateBorderName, Type = typeof(Border))]
    // Đổi thành partial: phần tiến độ phần trăm (Value/Maximum/ProgressUnit...) tách sang Loading.Progress.cs cho dễ đọc.
    public partial class Loading : Control
    {
        /// ReSharper disable once InconsistentNaming
        protected Border PART_Border;
        internal const string TemplateBorderName = "PART_Border";

        /// <summary> Get/set the speed ratio of the animation.</summary>
        public double SpeedRatio
        {
            get { return (double)GetValue(SpeedRatioProperty); }
            set { SetValue(SpeedRatioProperty, value); }
        }
        public static readonly DependencyProperty SpeedRatioProperty = DependencyProperty.Register(nameof(SpeedRatio), typeof(double),
            typeof(Loading), new PropertyMetadata(1d, OnSpeedRatioChanged));

        /// <summary> Get/set whether the loading is active.</summary>
        public bool IsActive
        {
            get { return (bool)GetValue(IsActiveProperty); }
            set { SetValue(IsActiveProperty, value); }
        }
        public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(nameof(IsActive), typeof(bool),
            typeof(Loading), new PropertyMetadata(true, OnIsActiveChanged));

        /// <summary>Kiểu hiển thị mặc định của thư viện (Wave, Ring, Pulse…). Chỉ có tác dụng với style mặc định (DefaultLoadingStyle);
        /// khi người dùng đặt Style/Template riêng thì Template của họ được dùng.</summary>
        public LoadingMode Mode
        {
            get { return (LoadingMode)GetValue(ModeProperty); }
            set { SetValue(ModeProperty, value); }
        }
        public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(nameof(Mode), typeof(LoadingMode),
            typeof(Loading), new PropertyMetadata(default(LoadingMode)));

        // Thêm Size: trước đây mỗi kiểu tự cố định Width/Height (16/25/40…) trong Trigger, muốn đổi cỡ phải đặt cả Width lẫn Height
        // và đặt sai còn bị Trigger đè. Nay style mặc định bind Width/Height theo Size → chỉ cần Size="24". Mỗi kiểu có Size mặc định riêng
        // (đặt trong style); đặt Width/Height trực tiếp vẫn được ưu tiên hơn Size.
        /// <summary>Kích thước chỉ báo (px). Kiểu tròn/vuông: Width = Height = Size; kiểu ngang (Wave, ThreeDots): Height = Size.</summary>
        public double Size
        {
            get { return (double)GetValue(SizeProperty); }
            set { SetValue(SizeProperty, value); }
        }
        public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(nameof(Size), typeof(double),
            typeof(Loading), new PropertyMetadata(40d), IsValidSize);

        // Chặn giá trị âm/vô hạn (Width/Height âm sẽ ném lỗi khi layout); NaN được phép (= tự co theo nội dung).
        private static bool IsValidSize(object value) => value is double d && (double.IsNaN(d) || (d >= 0 && !double.IsPositiveInfinity(d)));

        /// <summary>Tiền tố khoá style mặc định của thư viện, ví dụ "DefaultLoadingRingStyle".</summary>
        // Thêm tiện ích: lấy khoá style mặc định theo kiểu để gán trong code (FindResource(Loading.GetDefaultStyleKey(LoadingMode.Ring))).
        public static string GetDefaultStyleKey(LoadingMode mode) => $"DefaultLoading{mode}Style";

        /// <summary>Khoá ControlTemplate mặc định theo kiểu, ví dụ "LoadingRingTemplate".</summary>
        // Thêm tiện ích: người dùng tự viết style vẫn dùng lại được template có sẵn của thư viện.
        public static string GetDefaultTemplateKey(LoadingMode mode) => $"Loading{mode}Template";

        static Loading()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Loading), new FrameworkPropertyMetadata(typeof(Loading)));
        }

        private static void OnSpeedRatioChanged(DependencyObject o, DependencyPropertyChangedEventArgs e)
        {
            var li = (Loading)o;

            if (li.PART_Border == null || li.IsActive == false) { return; }

            SetStoryBoardSpeedRatio(li.PART_Border, (double)e.NewValue);
        }

        private static void OnIsActiveChanged(DependencyObject o, DependencyPropertyChangedEventArgs e)
        {
            var li = (Loading)o;

            if (li.PART_Border == null) { return; }

            if ((bool)e.NewValue == false)
            {
                VisualStateManager.GoToElementState(li.PART_Border, VisualStateNames.InactiveState.Name, false);
                li.PART_Border.SetCurrentValue(VisibilityProperty, Visibility.Collapsed);
            }
            else
            {
                VisualStateManager.GoToElementState(li.PART_Border, VisualStateNames.ActiveState.Name, false);

                li.PART_Border.SetCurrentValue(VisibilityProperty, Visibility.Visible);

                SetStoryBoardSpeedRatio(li.PART_Border, li.SpeedRatio);
            }
        }

        private static void SetStoryBoardSpeedRatio(FrameworkElement element, double speedRatio)
        {
            var activeStates = element.GetActiveVisualStates();
            foreach (var activeState in activeStates) activeState.Storyboard.SetSpeedRatio(element, speedRatio);
        }

        /// <summary>
        /// When overridden in a derived class, is invoked whenever application code or internal processes call 
        /// <see cref="System.Windows.FrameworkElement.ApplyTemplate()"/>.
        /// </summary>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            PART_Border = (Border)GetTemplateChild(TemplateBorderName);

            if (PART_Border == null) { return; }

            VisualStateManager.GoToElementState(PART_Border, IsActive ? VisualStateNames.ActiveState.Name : VisualStateNames.InactiveState.Name, false);

            SetStoryBoardSpeedRatio(PART_Border, SpeedRatio);

            PART_Border.SetCurrentValue(VisibilityProperty, IsActive ? Visibility.Visible : Visibility.Collapsed);
        }
    }
}
