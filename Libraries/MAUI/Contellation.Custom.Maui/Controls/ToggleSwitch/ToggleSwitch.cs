using Contellation.Custom.Core.Themes;

namespace Contellation.Custom.Maui.Controls
{
    /// <summary>
    /// Công tắc bật/tắt Contellation cho MAUI (tương đương ToggleSwitch của WPF): kế thừa <see cref="Switch"/>
    /// của MAUI (<see cref="Switch.IsToggled"/> hai chiều) và gắn màu theo chủ đề.
    /// </summary>
    /// <remarks>
    /// Màu nền khi bật = <see cref="ThemeKeys.AccentBrush"/>, nút tròn = <see cref="ThemeKeys.AccentForeground"/>
    /// (khi vô hiệu: <see cref="ThemeKeys.ControlDisabledForeground"/>). Màu nền khi tắt do nền tảng quyết định.
    /// </remarks>
    public class ToggleSwitch : Switch
    {
        /// <summary>
        /// Tạo công tắc với màu mặc định của Contellation.
        /// </summary>
        public ToggleSwitch()
        {
            ApplyColors();
        }

        /// <inheritdoc />
        protected override void OnPropertyChanged(string? propertyName = null)
        {
            base.OnPropertyChanged(propertyName);

            if (propertyName == IsEnabledProperty.PropertyName)
            {
                ApplyColors();
            }
        }

        private void ApplyColors()
        {
            SetDynamicResource(OnColorProperty, IsEnabled ? ThemeKeys.AccentBrush : ThemeKeys.ControlDisabledBorderBrush);
            SetDynamicResource(ThumbColorProperty, IsEnabled ? ThemeKeys.AccentForeground : ThemeKeys.ControlDisabledForeground);
        }
    }
}
