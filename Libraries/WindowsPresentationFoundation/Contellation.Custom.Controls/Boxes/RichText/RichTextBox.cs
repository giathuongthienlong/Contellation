using System.Windows;

// Đổi namespace về Contellation.Custom.Controls như mọi control khác: XAML dùng xmlns:controls/ui trỏ tới namespace này (trước đó lỗi MC3050 "Cannot find the type").
namespace Contellation.Custom.Controls
{
    public class RichTextBox : System.Windows.Controls.RichTextBox
    {
        // Thêm DefaultStyleKey: thiếu dòng này WPF dùng style của lớp cha → style/template trong file .xaml cùng tên không được áp dụng.
        static RichTextBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(RichTextBox), new FrameworkPropertyMetadata(typeof(RichTextBox)));
        }

        /// <summary>
        /// Gets or sets a value indicating whether the user can select text in the control.
        /// </summary>
        public bool IsTextSelectionEnabled
        {
            get { return (bool)GetValue(IsTextSelectionEnabledProperty); }
            set { SetValue(IsTextSelectionEnabledProperty, value); }
        }
        public static readonly DependencyProperty IsTextSelectionEnabledProperty = DependencyProperty.Register(nameof(IsTextSelectionEnabled), typeof(bool),
            typeof(RichTextBox), new PropertyMetadata(false));
    }
}
