using Contellation.Custom.Enums;
using System.Windows.Controls;
using System.Windows.Media;

namespace Contellation.Custom.Controls
{
    // Viết lại LoadingScreen thành lớp phủ (overlay) dùng được ngay:
    //  - Trước đây chỉ là ContentControl hiện ProgressRing cạnh Content, không có cách bật/tắt, không đổi kiểu/cỡ/màu chỉ báo.
    //  - Nay: Content = nội dung bị che; khi IsActive = true thì phủ một lớp (Background) lên trên, ở giữa là controls:Loading + Text.
    //  - Thuộc tính thống nhất với Loading: IsActive, Mode, Size, SpeedRatio; thêm Text (thông báo), IndicatorBrush (màu chỉ báo),
    //    IndicatorStyle (style riêng hoặc style mặc định của thư viện cho chỉ báo bên trong).
    /// <summary>Lớp phủ chờ tải: bọc nội dung và che nó lại bằng chỉ báo Loading + thông báo khi <see cref="IsActive"/> = true.</summary>
    [TemplatePart(Name = IndicatorPartName, Type = typeof(Loading))]
    public class LoadingScreen : ContentControl
    {
        internal const string IndicatorPartName = "PART_Indicator";

        private Loading? _indicator;

        // Thêm DefaultStyleKey: thiếu dòng này WPF dùng style của lớp cha → style/template trong file .xaml cùng tên không được áp dụng.
        static LoadingScreen()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(LoadingScreen), new FrameworkPropertyMetadata(typeof(LoadingScreen)));
        }

        /// <summary>Bật/tắt lớp phủ. Mặc định false (chỉ hiện Content).</summary>
        public bool IsActive
        {
            get { return (bool)GetValue(IsActiveProperty); }
            set { SetValue(IsActiveProperty, value); }
        }
        public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(nameof(IsActive), typeof(bool),
            typeof(LoadingScreen), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        /// <summary>Thông báo hiển thị dưới chỉ báo (để trống thì ẩn).</summary>
        public string? Text
        {
            get { return (string?)GetValue(TextProperty); }
            set { SetValue(TextProperty, value); }
        }
        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string),
            typeof(LoadingScreen), new PropertyMetadata(null));

        /// <summary>Kiểu chỉ báo mặc định của thư viện (bị bỏ qua nếu <see cref="IndicatorStyle"/> đặt Template riêng).</summary>
        public LoadingMode Mode
        {
            get { return (LoadingMode)GetValue(ModeProperty); }
            set { SetValue(ModeProperty, value); }
        }
        public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(nameof(Mode), typeof(LoadingMode),
            typeof(LoadingScreen), new PropertyMetadata(LoadingMode.Ring));

        /// <summary>Cỡ chỉ báo; NaN = dùng cỡ mặc định của kiểu/style.</summary>
        public double Size
        {
            get { return (double)GetValue(SizeProperty); }
            set { SetValue(SizeProperty, value); }
        }
        public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(nameof(Size), typeof(double),
            typeof(LoadingScreen), new PropertyMetadata(double.NaN, OnIndicatorPropertyChanged));

        /// <summary>Tốc độ hoạt ảnh của chỉ báo.</summary>
        public double SpeedRatio
        {
            get { return (double)GetValue(SpeedRatioProperty); }
            set { SetValue(SpeedRatioProperty, value); }
        }
        public static readonly DependencyProperty SpeedRatioProperty = DependencyProperty.Register(nameof(SpeedRatio), typeof(double),
            typeof(LoadingScreen), new PropertyMetadata(1d));

        /// <summary>Màu chỉ báo (Foreground của Loading bên trong). Foreground của LoadingScreen dùng cho Text.</summary>
        public Brush? IndicatorBrush
        {
            get { return (Brush?)GetValue(IndicatorBrushProperty); }
            set { SetValue(IndicatorBrushProperty, value); }
        }
        public static readonly DependencyProperty IndicatorBrushProperty = DependencyProperty.Register(nameof(IndicatorBrush), typeof(Brush),
            typeof(LoadingScreen), new PropertyMetadata(null));

        /// <summary>Style cho chỉ báo bên trong: style của người dùng hoặc style có sẵn, ví dụ {StaticResource DefaultLoadingPulseStyle}.
        /// Null = style mặc định (đổi theo <see cref="Mode"/>).</summary>
        public Style? IndicatorStyle
        {
            get { return (Style?)GetValue(IndicatorStyleProperty); }
            set { SetValue(IndicatorStyleProperty, value); }
        }
        public static readonly DependencyProperty IndicatorStyleProperty = DependencyProperty.Register(nameof(IndicatorStyle), typeof(Style),
            typeof(LoadingScreen), new PropertyMetadata(null, OnIndicatorPropertyChanged));

        // ---------------- Thêm (yêu cầu tiến độ phần trăm theo số lượng/dung lượng) ----------------
        // Các thuộc tính dưới đây chỉ chuyển tiếp xuống chỉ báo PART_Indicator (controls:Loading) qua TemplateBinding,
        // để lớp phủ hiện được "12.3 MB / 50 MB (24%)" mà người dùng không phải tự viết template. Ý nghĩa giống hệt trên Loading.

        /// <summary>true (mặc định) = hoạt ảnh chờ; false = hiện tiến độ theo Value/Maximum.</summary>
        public bool IsIndeterminate
        {
            get { return (bool)GetValue(IsIndeterminateProperty); }
            set { SetValue(IsIndeterminateProperty, value); }
        }
        public static readonly DependencyProperty IsIndeterminateProperty = Loading.IsIndeterminateProperty.AddOwner(typeof(LoadingScreen),
            new PropertyMetadata(true));

        /// <summary>Đã xong (số mục / số byte / phần trăm theo <see cref="ProgressUnit"/>).</summary>
        public double Value
        {
            get { return (double)GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }
        public static readonly DependencyProperty ValueProperty = Loading.ValueProperty.AddOwner(typeof(LoadingScreen),
            new PropertyMetadata(0d));

        /// <summary>Tổng (mặc định 100).</summary>
        public double Maximum
        {
            get { return (double)GetValue(MaximumProperty); }
            set { SetValue(MaximumProperty, value); }
        }
        public static readonly DependencyProperty MaximumProperty = Loading.MaximumProperty.AddOwner(typeof(LoadingScreen),
            new PropertyMetadata(100d));

        /// <summary>Đơn vị: Percent / Count / Bytes.</summary>
        public LoadingProgressUnit ProgressUnit
        {
            get { return (LoadingProgressUnit)GetValue(ProgressUnitProperty); }
            set { SetValue(ProgressUnitProperty, value); }
        }
        public static readonly DependencyProperty ProgressUnitProperty = Loading.ProgressUnitProperty.AddOwner(typeof(LoadingScreen),
            new PropertyMetadata(LoadingProgressUnit.Percent));

        /// <summary>Vòng (mặc định) hay thanh.</summary>
        public LoadingProgressShape ProgressShape
        {
            get { return (LoadingProgressShape)GetValue(ProgressShapeProperty); }
            set { SetValue(ProgressShapeProperty, value); }
        }
        public static readonly DependencyProperty ProgressShapeProperty = Loading.ProgressShapeProperty.AddOwner(typeof(LoadingScreen),
            new PropertyMetadata(LoadingProgressShape.Ring));

        /// <summary>Định dạng chữ tiến độ ({0} %, {1} đã xong, {2} tổng, {3} "42%"); null = mặc định.</summary>
        public string? ProgressTextFormat
        {
            get { return (string?)GetValue(ProgressTextFormatProperty); }
            set { SetValue(ProgressTextFormatProperty, value); }
        }
        public static readonly DependencyProperty ProgressTextFormatProperty = Loading.ProgressTextFormatProperty.AddOwner(typeof(LoadingScreen),
            new PropertyMetadata(null));

        /// <summary>Hiện chữ tiến độ (mặc định true).</summary>
        public bool ShowProgressText
        {
            get { return (bool)GetValue(ShowProgressTextProperty); }
            set { SetValue(ShowProgressTextProperty, value); }
        }
        public static readonly DependencyProperty ShowProgressTextProperty = Loading.ShowProgressTextProperty.AddOwner(typeof(LoadingScreen),
            new PropertyMetadata(true));

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _indicator = GetTemplateChild(IndicatorPartName) as Loading;
            ApplyIndicatorSettings();
        }

        private static void OnIndicatorPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((LoadingScreen)d).ApplyIndicatorSettings();

        // Đặt Style/Size cho chỉ báo trong code thay vì TemplateBinding: nếu bind thẳng thì giá trị null/NaN thành giá trị cục bộ
        // → chặn style ngầm định (Style=null) hoặc đè Size mặc định của từng kiểu (Size=NaN). Khi không đặt thì ClearValue để style tự quyết.
        private void ApplyIndicatorSettings()
        {
            if (_indicator == null) { return; }

            if (IndicatorStyle != null) { _indicator.Style = IndicatorStyle; }
            else { _indicator.ClearValue(StyleProperty); }

            if (!double.IsNaN(Size)) { _indicator.Size = Size; }
            else { _indicator.ClearValue(Loading.SizeProperty); }
        }
    }
}
