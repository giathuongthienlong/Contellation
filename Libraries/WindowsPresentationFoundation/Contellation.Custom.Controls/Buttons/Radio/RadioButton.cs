using System.Windows;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// RadioButton của Contellation (vòng tròn chọn theo giao diện thư viện). Dùng tiền tố <c>ui:</c>.
    /// </summary>
    /// <example>
    /// <code>
    /// &lt;ui:RadioButton Content="Nam" GroupName="Gender" IsChecked="{Binding IsMale}" /&gt;
    /// &lt;ui:RadioButton Content="Nữ" GroupName="Gender" /&gt;
    /// </code>
    /// </example>
    public class RadioButton : System.Windows.Controls.RadioButton
    {
        /// <summary>Dùng style mặc định riêng của <see cref="RadioButton"/>.</summary>
        static RadioButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(RadioButton), new FrameworkPropertyMetadata(typeof(RadioButton)));
        }
    }
}
