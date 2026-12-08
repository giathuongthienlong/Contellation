using System.Windows;
using System.Windows.Media;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// CheckBox của Contellation: đổi biểu tượng theo trạng thái <see cref="System.Windows.Controls.Primitives.ToggleButton.IsChecked"/>
    /// (<see langword="true"/> / <see langword="false"/> / <see langword="null"/>), biểu tượng tùy chỉnh bằng Kind của Contellation.Icons.
    /// </summary>
    /// <remarks>
    /// Dùng tiền tố <c>ui:</c> để không nhầm với <see cref="System.Windows.Controls.CheckBox"/>.
    /// Ba trạng thái: đặt <c>IsThreeState="True"</c>. Hướng dẫn: <c>Boxes/Check/ReadMe.md</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// &lt;ui:CheckBox Content="Ghi nhớ" IsChecked="{Binding Remember}" /&gt;
    /// &lt;ui:CheckBox Content="Yêu thích" CheckedIcon="fa:Heart" UncheckedIcon="fa:Heart" IconForeground="Red" /&gt;
    /// &lt;ui:CheckBox Content="Tất cả" IsThreeState="True" IndeterminateIcon="fa:Square" /&gt;
    /// </code>
    /// </example>
    public class CheckBox : System.Windows.Controls.CheckBox
    {
        /// <summary>Dùng style mặc định riêng của <see cref="CheckBox"/>.</summary>
        static CheckBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(CheckBox), new FrameworkPropertyMetadata(typeof(CheckBox)));
        }

        /// <summary>Khởi tạo <see cref="CheckBox"/>.</summary>
        public CheckBox()
        {
            UpdateCurrentIcon();
        }

        /// <summary>Biểu tượng khi <c>IsChecked == true</c> (Kind: chuỗi "fa:Check", enum hoặc IconGlyph). Mặc định <c>fa:Check</c>.</summary>
        public object? CheckedIcon
        {
            get => GetValue(CheckedIconProperty);
            set => SetValue(CheckedIconProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="CheckedIcon"/>.</summary>
        public static readonly DependencyProperty CheckedIconProperty = DependencyProperty.Register(nameof(CheckedIcon),
            typeof(object), typeof(CheckBox), new PropertyMetadata("fa:Check", OnIconChanged));

        /// <summary>Biểu tượng khi <c>IsChecked == false</c>. Mặc định <see langword="null"/> (ô trống).</summary>
        public object? UncheckedIcon
        {
            get => GetValue(UncheckedIconProperty);
            set => SetValue(UncheckedIconProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="UncheckedIcon"/>.</summary>
        public static readonly DependencyProperty UncheckedIconProperty = DependencyProperty.Register(nameof(UncheckedIcon),
            typeof(object), typeof(CheckBox), new PropertyMetadata(null, OnIconChanged));

        /// <summary>Biểu tượng khi <c>IsChecked == null</c> (cần <c>IsThreeState="True"</c> để người dùng bấm tới). Mặc định <c>fa:Minus</c>.</summary>
        public object? IndeterminateIcon
        {
            get => GetValue(IndeterminateIconProperty);
            set => SetValue(IndeterminateIconProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IndeterminateIcon"/>.</summary>
        public static readonly DependencyProperty IndeterminateIconProperty = DependencyProperty.Register(nameof(IndeterminateIcon),
            typeof(object), typeof(CheckBox), new PropertyMetadata("fa:Minus", OnIconChanged));

        /// <summary>Biểu tượng đang hiển thị theo trạng thái hiện tại. Chỉ đọc (template dùng).</summary>
        public object? CurrentIcon
        {
            get => GetValue(CurrentIconProperty);
            private set => SetValue(CurrentIconPropertyKey, value);
        }

        private static readonly DependencyPropertyKey CurrentIconPropertyKey = DependencyProperty.RegisterReadOnly(nameof(CurrentIcon),
            typeof(object), typeof(CheckBox), new PropertyMetadata(null));

        /// <summary>Định danh thuộc tính phụ thuộc chỉ đọc <see cref="CurrentIcon"/>.</summary>
        public static readonly DependencyProperty CurrentIconProperty = CurrentIconPropertyKey.DependencyProperty;

        /// <summary>Cỡ biểu tượng (px). Mặc định 14.</summary>
        public double IconSize
        {
            get => (double)GetValue(IconSizeProperty);
            set => SetValue(IconSizeProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IconSize"/>.</summary>
        public static readonly DependencyProperty IconSizeProperty = DependencyProperty.Register(nameof(IconSize),
            typeof(double), typeof(CheckBox), new PropertyMetadata(14d));

        /// <summary>Màu biểu tượng. Style mặc định gán màu chữ đậm của giao diện.</summary>
        public Brush? IconForeground
        {
            get => (Brush?)GetValue(IconForegroundProperty);
            set => SetValue(IconForegroundProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IconForeground"/>.</summary>
        public static readonly DependencyProperty IconForegroundProperty = DependencyProperty.Register(nameof(IconForeground),
            typeof(Brush), typeof(CheckBox), new PropertyMetadata(null));

        /// <summary>Nền ô khi đã đánh dấu hoặc ở trạng thái chưa xác định.</summary>
        public Brush? CheckedBackground
        {
            get => (Brush?)GetValue(CheckedBackgroundProperty);
            set => SetValue(CheckedBackgroundProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="CheckedBackground"/>.</summary>
        public static readonly DependencyProperty CheckedBackgroundProperty = DependencyProperty.Register(nameof(CheckedBackground),
            typeof(Brush), typeof(CheckBox), new PropertyMetadata(null));

        /// <summary>Kích thước ô vuông (px). Mặc định 22.</summary>
        public double BoxSize
        {
            get => (double)GetValue(BoxSizeProperty);
            set => SetValue(BoxSizeProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="BoxSize"/>.</summary>
        public static readonly DependencyProperty BoxSizeProperty = DependencyProperty.Register(nameof(BoxSize),
            typeof(double), typeof(CheckBox), new PropertyMetadata(22d));

        /// <inheritdoc />
        protected override void OnChecked(RoutedEventArgs e)
        {
            UpdateCurrentIcon();
            base.OnChecked(e);
        }

        /// <inheritdoc />
        protected override void OnUnchecked(RoutedEventArgs e)
        {
            UpdateCurrentIcon();
            base.OnUnchecked(e);
        }

        /// <inheritdoc />
        protected override void OnIndeterminate(RoutedEventArgs e)
        {
            UpdateCurrentIcon();
            base.OnIndeterminate(e);
        }

        private static void OnIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((CheckBox)d).UpdateCurrentIcon();

        private void UpdateCurrentIcon()
        {
            CurrentIcon = IsChecked switch
            {
                true => CheckedIcon,
                false => UncheckedIcon,
                null => IndeterminateIcon,
            };
        }
    }
}
