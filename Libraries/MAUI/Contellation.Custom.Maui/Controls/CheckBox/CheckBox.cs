using Contellation.Custom.Core.Themes;
using System.Windows.Input;

namespace Contellation.Custom.Maui.Controls
{
    /// <summary>
    /// Hộp kiểm Contellation cho MAUI (tương đương CheckBox của WPF): <see cref="IsChecked"/> hai chiều,
    /// chữ <see cref="Text"/> bên phải, màu theo chủ đề.
    /// </summary>
    /// <remarks>
    /// Dựng từ <see cref="Border"/> (ô vuông, hiện dấu ✓ khi chọn) + <see cref="Label"/>, nhận chạm toàn bộ vùng control.
    /// Ô được chọn dùng màu nhấn (<see cref="ThemeKeys.AccentBrush"/>), chữ ✓ dùng <see cref="ThemeKeys.AccentForeground"/>.
    /// Khi <see cref="VisualElement.IsEnabled"/> = <c>false</c> dùng bộ màu "disabled". Chưa hỗ trợ trạng thái "không xác định" (ba trạng thái).
    /// </remarks>
    public class CheckBox : ContentView
    {
        /// <summary>Định danh thuộc tính <see cref="IsChecked"/> (mặc định hai chiều).</summary>
        public static readonly BindableProperty IsCheckedProperty = BindableProperty.Create(
            nameof(IsChecked), typeof(bool), typeof(CheckBox), false, BindingMode.TwoWay,
            propertyChanged: (_bindable, _oldValue, _newValue) => ((CheckBox)_bindable).OnIsCheckedChanged((bool)_newValue));

        /// <summary>Định danh thuộc tính <see cref="Text"/>.</summary>
        public static readonly BindableProperty TextProperty = BindableProperty.Create(
            nameof(Text), typeof(string), typeof(CheckBox), string.Empty,
            propertyChanged: (_bindable, _oldValue, _newValue) => ((CheckBox)_bindable).UpdateText());

        /// <summary>Định danh thuộc tính <see cref="Command"/>.</summary>
        public static readonly BindableProperty CommandProperty = BindableProperty.Create(
            nameof(Command), typeof(ICommand), typeof(CheckBox), null);

        private readonly Border _box;
        private readonly Label _glyph;
        private readonly Label _label;

        /// <summary>
        /// Tạo hộp kiểm với giao diện mặc định của Contellation.
        /// </summary>
        public CheckBox()
        {
            _glyph = new Label
            {
                Text = "✓",
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                IsVisible = false
            };
            _glyph.SetDynamicResource(Label.TextColorProperty, ThemeKeys.AccentForeground);

            _box = new Border
            {
                WidthRequest = 22,
                HeightRequest = 22,
                VerticalOptions = LayoutOptions.Center,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 4 },
                Content = _glyph
            };
            _box.SetDynamicResource(Border.StrokeThicknessProperty, ThemeKeys.ControlBorderThickness);

            _label = new Label { VerticalOptions = LayoutOptions.Center, IsVisible = false };
            _label.SetDynamicResource(Label.FontSizeProperty, ThemeKeys.ControlFontSize);

            var row = new HorizontalStackLayout { Spacing = 8, VerticalOptions = LayoutOptions.Center };
            row.Children.Add(_box);
            row.Children.Add(_label);
            Content = row;

            var tap = new TapGestureRecognizer();
            tap.Tapped += (_sender, _e) => Toggle();
            GestureRecognizers.Add(tap);

            SemanticProperties.SetDescription(this, "Hộp kiểm");
            ApplyColors();
            UpdateText();
        }

        /// <summary>Xảy ra khi <see cref="IsChecked"/> thay đổi.</summary>
        public event EventHandler<CheckedChangedEventArgs>? CheckedChanged;

        /// <summary>Đã chọn hay chưa (mặc định hai chiều).</summary>
        public bool IsChecked
        {
            get => (bool)GetValue(IsCheckedProperty);
            set => SetValue(IsCheckedProperty, value);
        }

        /// <summary>Chữ hiển thị bên phải ô.</summary>
        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        /// <summary>Lệnh chạy sau khi người dùng chạm làm đổi <see cref="IsChecked"/> (tham số là giá trị mới).</summary>
        public ICommand? Command
        {
            get => (ICommand?)GetValue(CommandProperty);
            set => SetValue(CommandProperty, value);
        }

        /// <summary>Đảo <see cref="IsChecked"/> (như khi người dùng chạm).</summary>
        public void Toggle()
        {
            if (!IsEnabled) { return; }

            IsChecked = !IsChecked;
            if (Command?.CanExecute(IsChecked) == true)
            {
                Command.Execute(IsChecked);
            }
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

        private void OnIsCheckedChanged(bool _newValue)
        {
            ApplyColors();
            SemanticProperties.SetDescription(this, _newValue ? "Hộp kiểm, đã chọn" : "Hộp kiểm, chưa chọn");
            CheckedChanged?.Invoke(this, new CheckedChangedEventArgs(_newValue));
        }

        private void UpdateText()
        {
            if (_label is null) { return; }

            _label.Text = Text;
            _label.IsVisible = !string.IsNullOrEmpty(Text);
        }

        private void ApplyColors()
        {
            if (_box is null) { return; }

            _glyph.IsVisible = IsChecked;

            if (!IsEnabled)
            {
                _box.SetDynamicResource(Border.StrokeProperty, ThemeKeys.ControlDisabledBorderBrush);
                _box.SetDynamicResource(BackgroundColorProperty, IsChecked ? ThemeKeys.ControlDisabledBorderBrush : ThemeKeys.ControlDisabledBackground);
                _label.SetDynamicResource(Label.TextColorProperty, ThemeKeys.ControlDisabledForeground);
                return;
            }

            _box.SetDynamicResource(Border.StrokeProperty, IsChecked ? ThemeKeys.AccentBrush : ThemeKeys.ControlBorderBrush);
            _box.SetDynamicResource(BackgroundColorProperty, IsChecked ? ThemeKeys.AccentBrush : ThemeKeys.ControlBackground);
            _label.SetDynamicResource(Label.TextColorProperty, ThemeKeys.ControlForeground);
        }
    }
}
