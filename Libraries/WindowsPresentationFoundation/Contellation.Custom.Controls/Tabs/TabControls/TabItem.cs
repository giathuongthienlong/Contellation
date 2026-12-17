namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Thêm mới (mục 4): thẻ của <see cref="TabControl"/> kéo-thả trong thư viện.
    /// Hiện nút đóng khi <see cref="TabControl.ShowCloseButton"/> = true và <see cref="IsClosable"/> = true.
    /// </summary>
    public class TabItem : System.Windows.Controls.TabItem
    {
        static TabItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(TabItem), new FrameworkPropertyMetadata(typeof(TabItem)));
        }

        /// <summary>Cho phép đóng thẻ này bằng nút X (mặc định true).</summary>
        public bool IsClosable
        {
            get => (bool)GetValue(IsClosableProperty);
            set => SetValue(IsClosableProperty, value);
        }
        public static readonly DependencyProperty IsClosableProperty = DependencyProperty.Register(nameof(IsClosable), typeof(bool),
            typeof(TabItem), new PropertyMetadata(true));

        /// <summary>Cho phép kéo thẻ này (mặc định true).</summary>
        public bool IsDraggable
        {
            get => (bool)GetValue(IsDraggableProperty);
            set => SetValue(IsDraggableProperty, value);
        }
        public static readonly DependencyProperty IsDraggableProperty = DependencyProperty.Register(nameof(IsDraggable), typeof(bool),
            typeof(TabItem), new PropertyMetadata(true));

        private static readonly DependencyPropertyKey IsDraggingPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsDragging), typeof(bool),
            typeof(TabItem), new PropertyMetadata(false));
        public static readonly DependencyProperty IsDraggingProperty = IsDraggingPropertyKey.DependencyProperty;

        /// <summary>Thẻ đang được kéo (chỉ đọc; dùng cho trigger trong template).</summary>
        public bool IsDragging => (bool)GetValue(IsDraggingProperty);

        internal void SetIsDragging(bool value) => SetValue(IsDraggingPropertyKey, value);
    }
}
