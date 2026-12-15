namespace Contellation.Custom.Controls
{
    public class Card : System.Windows.Controls.ContentControl
    {
        // Thêm DefaultStyleKey: thiếu dòng này WPF dùng style của lớp cha → style/template trong file .xaml cùng tên không được áp dụng.
        static Card()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Card), new FrameworkPropertyMetadata(typeof(Card)));
        }

        /// <summary>
        /// Gets or sets additional content displayed at the bottom.
        /// </summary>
        public object? Footer
        {
            get { return GetValue(FooterProperty); }
            set { SetValue(FooterProperty, value); }
        }
        public static readonly DependencyProperty FooterProperty = DependencyProperty.Register(nameof(Footer), typeof(object),
            typeof(Card), new PropertyMetadata(null, OnFooterChanged));

        /// <summary>
        /// Gets a value indicating whether the <see cref="Card"/> has a <see cref="Footer"/>.
        /// </summary>
        public bool HasFooter
        {
            get { return (bool)GetValue(HasFooterProperty); }
            internal set { SetValue(HasFooterProperty, value); }
        }
        public static readonly DependencyProperty HasFooterProperty = DependencyProperty.Register(nameof(HasFooter), typeof(bool),
            typeof(Card), new PropertyMetadata(false));

        private static void OnFooterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not Card control) { return; }

            control.SetValue(HasFooterProperty, control.Footer != null);
        }
    }
}
