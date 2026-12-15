using Contellation.Custom.Controls.Cards.Control;
using System.Windows.Automation.Peers;

namespace Contellation.Custom.Controls
{

    public class CardControl : System.Windows.Controls.Primitives.ButtonBase
    {
        // Thêm DefaultStyleKey: thiếu dòng này WPF dùng style của lớp cha → style/template trong file .xaml cùng tên không được áp dụng.
        static CardControl()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(CardControl), new FrameworkPropertyMetadata(typeof(CardControl)));
        }

        /// <summary>
        /// Gets or sets header which is used for each item in the control.
        /// </summary>
        public object? Header
        {
            get { return GetValue(HeaderProperty); }
            set { SetValue(HeaderProperty, value); }
        }
        public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header), typeof(object),
            typeof(CardControl), new PropertyMetadata(null));

        /// <summary>
        /// Gets or sets displayed <see cref="Icon"/>.
        /// </summary>
        public string? Icon
        {
            get { return (string?)GetValue(IconProperty); }
            set { SetValue(IconProperty, value); }
        }
        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(nameof(Icon), typeof(string),
            typeof(CardControl), new PropertyMetadata(null));

        /// <summary>
        /// Gets or sets displayed <see cref="Icon"/>.
        /// </summary>
        public FontFamily? FontFamilyIcon
        {
            get { return (FontFamily?)GetValue(FontFamilyIconProperty); }
            set { SetValue(FontFamilyIconProperty, value); }
        }
        // Sửa: trước đăng ký bằng nameof(Icon) → trùng tên với IconProperty trên cùng kiểu → ArgumentException khi khởi tạo kiểu CardControl.
        public static readonly DependencyProperty FontFamilyIconProperty = DependencyProperty.Register(nameof(FontFamilyIcon), typeof(FontFamily),
            typeof(CardControl), new PropertyMetadata(null));

        /// <summary>
        /// Gets or sets a value indicating whether to display the chevron icon on the right side of the card.
        /// </summary>
        public bool IsVisibleIcon
        {
            get { return (bool)GetValue(IsVisibleIconProperty); }
            set { SetValue(IsVisibleIconProperty, value); }
        }
        public static readonly DependencyProperty IsVisibleIconProperty = DependencyProperty.Register(nameof(IsVisibleIcon), typeof(bool),
            typeof(CardControl), new PropertyMetadata(false));

        /// <summary>
        /// Gets or sets the corner radius of the control.
        /// </summary>
        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius),
            typeof(CardControl), new PropertyMetadata(new CornerRadius(0)));

        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new CardControlAutomationPeer(this);
        }
    }
}
