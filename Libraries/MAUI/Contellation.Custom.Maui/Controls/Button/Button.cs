using Contellation.Custom.Core.Themes;
using Contellation.Custom.Enums.Control;

namespace Contellation.Custom.Maui.Controls
{
    /// <summary>
    /// Nút bấm Contellation cho MAUI: thêm <see cref="Appearance"/> (giống WPF) và tự lấy màu theo chủ đề.
    /// </summary>
    /// <remarks>
    /// Màu được gắn bằng <c>SetDynamicResource</c> theo <see cref="ThemeKeys"/> nên đổi Light/Dark lúc chạy.
    /// <see cref="Microsoft.Maui.Controls.Button.CornerRadius"/> của MAUI là số nguyên; mặc định 4 (bằng ControlCornerRadius).
    /// Nếu tự đặt BackgroundColor/TextColor thì giá trị đó thắng cho tới khi <see cref="Appearance"/> đổi lại.
    /// </remarks>
    public class Button : Microsoft.Maui.Controls.Button
    {
        /// <summary>Định danh thuộc tính <see cref="Appearance"/>.</summary>
        public static readonly BindableProperty AppearanceProperty = BindableProperty.Create(
            nameof(Appearance), typeof(ControlAppearance), typeof(Button), ControlAppearance.Primary,
            propertyChanged: (_bindable, _oldValue, _newValue) => ((Button)_bindable).ApplyAppearance());

        /// <summary>
        /// Tạo nút với kích thước/màu mặc định của Contellation.
        /// </summary>
        public Button()
        {
            CornerRadius = 4;
            SetDynamicResource(PaddingProperty, ThemeKeys.ControlPadding);
            SetDynamicResource(FontSizeProperty, ThemeKeys.ControlFontSize);
            ApplyAppearance();
        }

        /// <summary>
        /// Kiểu màu của nút (mặc định <see cref="ControlAppearance.Primary"/> - màu nhấn), giống Button.Appearance của WPF.
        /// </summary>
        public ControlAppearance Appearance
        {
            get => (ControlAppearance)GetValue(AppearanceProperty);
            set => SetValue(AppearanceProperty, value);
        }

        /// <inheritdoc />
        protected override void OnPropertyChanged(string? propertyName = null)
        {
            base.OnPropertyChanged(propertyName);

            if (propertyName == IsEnabledProperty.PropertyName)
            {
                ApplyAppearance();
            }
        }

        /// <summary>
        /// Gắn lại màu nền/chữ/viền theo <see cref="Appearance"/> và trạng thái <see cref="VisualElement.IsEnabled"/>.
        /// </summary>
        protected virtual void ApplyAppearance()
        {
            BorderWidth = 0;

            if (!IsEnabled)
            {
                SetDynamicResource(BackgroundColorProperty, ThemeKeys.ControlDisabledBackground);
                SetDynamicResource(TextColorProperty, ThemeKeys.ControlDisabledForeground);
                SetDynamicResource(BorderColorProperty, ThemeKeys.ControlDisabledBorderBrush);
                BorderWidth = 1;
                return;
            }

            switch (Appearance)
            {
                case ControlAppearance.Secondary:
                    SetDynamicResource(BackgroundColorProperty, ThemeKeys.ControlBackground);
                    SetDynamicResource(TextColorProperty, ThemeKeys.ControlForeground);
                    SetDynamicResource(BorderColorProperty, ThemeKeys.ControlBorderBrush);
                    BorderWidth = 1;
                    break;
                case ControlAppearance.Info:
                    SetColors(ThemeKeys.InfoBrush, ThemeKeys.AccentForeground);
                    break;
                case ControlAppearance.Success:
                    SetColors(ThemeKeys.SuccessBrush, ThemeKeys.AccentForeground);
                    break;
                case ControlAppearance.Caution:
                    SetColors(ThemeKeys.CautionBrush, ThemeKeys.AccentForeground);
                    break;
                case ControlAppearance.Danger:
                    SetColors(ThemeKeys.DangerBrush, ThemeKeys.AccentForeground);
                    break;
                case ControlAppearance.Dark:
                    // Dark/Light là màu cố định, không đổi theo chủ đề (giống palette WPF).
                    BackgroundColor = Color.FromArgb("#FF2B2B2B");
                    TextColor = Colors.White;
                    break;
                case ControlAppearance.Light:
                    BackgroundColor = Colors.White;
                    TextColor = Color.FromArgb("#FF2B2B2B");
                    break;
                case ControlAppearance.Transparent:
                    BackgroundColor = Colors.Transparent;
                    SetDynamicResource(TextColorProperty, ThemeKeys.ControlForeground);
                    break;
                default:
                    SetColors(ThemeKeys.AccentBrush, ThemeKeys.AccentForeground);
                    break;
            }
        }

        private void SetColors(string _backgroundKey, string _foregroundKey)
        {
            SetDynamicResource(BackgroundColorProperty, _backgroundKey);
            SetDynamicResource(TextColorProperty, _foregroundKey);
        }
    }
}
