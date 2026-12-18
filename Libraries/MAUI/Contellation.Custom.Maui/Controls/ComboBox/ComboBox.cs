using Contellation.Custom.Core.Themes;
using System.Collections;

namespace Contellation.Custom.Maui.Controls
{
    /// <summary>
    /// Ô chọn trong danh sách Contellation cho MAUI (tương đương ComboBox của WPF, chưa có chế độ gõ chữ):
    /// <see cref="ItemsSource"/>, <see cref="SelectedItem"/>/<see cref="SelectedIndex"/> hai chiều, <see cref="DisplayMemberPath"/>.
    /// </summary>
    /// <remarks>
    /// Dựng từ <see cref="Border"/> + <see cref="Picker"/> của MAUI + mũi tên ▾ (không nhận chạm) nên danh sách mở theo cách
    /// của từng nền tảng. Màu theo <see cref="ThemeKeys"/>. Trên Android, <c>builder.UseContellationControls()</c> còn bỏ đường gạch chân mặc định
    /// của Picker để không bị hai viền; trên Windows/iOS/Mac Catalyst viền gốc của Picker có thể còn hiện (chưa kiểm tra trên các nền tảng này).
    /// </remarks>
    public class ComboBox : ContentView
    {
        /// <summary>Định danh thuộc tính <see cref="ItemsSource"/>.</summary>
        public static readonly BindableProperty ItemsSourceProperty = BindableProperty.Create(
            nameof(ItemsSource), typeof(IList), typeof(ComboBox), null);

        /// <summary>Định danh thuộc tính <see cref="SelectedItem"/> (mặc định hai chiều).</summary>
        public static readonly BindableProperty SelectedItemProperty = BindableProperty.Create(
            nameof(SelectedItem), typeof(object), typeof(ComboBox), null, BindingMode.TwoWay);

        /// <summary>Định danh thuộc tính <see cref="SelectedIndex"/> (mặc định hai chiều).</summary>
        public static readonly BindableProperty SelectedIndexProperty = BindableProperty.Create(
            nameof(SelectedIndex), typeof(int), typeof(ComboBox), -1, BindingMode.TwoWay);

        /// <summary>Định danh thuộc tính <see cref="Placeholder"/>.</summary>
        public static readonly BindableProperty PlaceholderProperty = BindableProperty.Create(
            nameof(Placeholder), typeof(string), typeof(ComboBox), string.Empty);

        /// <summary>Định danh thuộc tính <see cref="DisplayMemberPath"/>.</summary>
        public static readonly BindableProperty DisplayMemberPathProperty = BindableProperty.Create(
            nameof(DisplayMemberPath), typeof(string), typeof(ComboBox), string.Empty,
            propertyChanged: (_bindable, _oldValue, _newValue) => ((ComboBox)_bindable).UpdateDisplayBinding());

        private readonly Border _border;
        private readonly Label _arrow;

        /// <summary>
        /// Tạo ô chọn với giao diện mặc định của Contellation.
        /// </summary>
        public ComboBox()
        {
            InnerPicker = new ContellationPicker { VerticalOptions = LayoutOptions.Center, BackgroundColor = Colors.Transparent };
            InnerPicker.SetBinding(Picker.ItemsSourceProperty, new Binding(nameof(ItemsSource), source: this));
            InnerPicker.SetBinding(Picker.SelectedItemProperty, new Binding(nameof(SelectedItem), BindingMode.TwoWay, source: this));
            InnerPicker.SetBinding(Picker.SelectedIndexProperty, new Binding(nameof(SelectedIndex), BindingMode.TwoWay, source: this));
            InnerPicker.SetBinding(Picker.TitleProperty, new Binding(nameof(Placeholder), source: this));
            InnerPicker.SetDynamicResource(Picker.TextColorProperty, ThemeKeys.ControlForeground);
            InnerPicker.SetDynamicResource(Picker.TitleColorProperty, ThemeKeys.ControlPlaceholderForeground);
            InnerPicker.SetDynamicResource(Picker.FontSizeProperty, ThemeKeys.ControlFontSize);
            InnerPicker.SelectedIndexChanged += OnPickerSelectedIndexChanged;

            _arrow = new Label
            {
                Text = "▾",
                FontSize = 14,
                Margin = new Thickness(0, 0, 8, 0),
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.Center,
                InputTransparent = true
            };
            _arrow.SetDynamicResource(Label.TextColorProperty, ThemeKeys.ControlForegroundSecondary);

            var grid = new Grid();
            grid.Add(InnerPicker);
            grid.Add(_arrow);

            _border = new Border
            {
                Padding = new Thickness(8, 0, 4, 0),
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 4 },
                Content = grid
            };
            _border.SetDynamicResource(Border.StrokeProperty, ThemeKeys.ControlBorderBrush);
            _border.SetDynamicResource(Border.StrokeThicknessProperty, ThemeKeys.ControlBorderThickness);
            _border.SetDynamicResource(BackgroundColorProperty, ThemeKeys.ControlBackground);

            Content = _border;
        }

        /// <summary>Xảy ra khi mục đang chọn thay đổi.</summary>
        public event EventHandler? SelectionChanged;

        /// <summary>Danh sách mục để chọn.</summary>
        public IList? ItemsSource
        {
            get => (IList?)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        /// <summary>Mục đang chọn (mặc định hai chiều).</summary>
        public object? SelectedItem
        {
            get => GetValue(SelectedItemProperty);
            set => SetValue(SelectedItemProperty, value);
        }

        /// <summary>Chỉ số mục đang chọn, -1 nếu chưa chọn (mặc định hai chiều).</summary>
        public int SelectedIndex
        {
            get => (int)GetValue(SelectedIndexProperty);
            set => SetValue(SelectedIndexProperty, value);
        }

        /// <summary>Chữ gợi ý khi chưa chọn mục nào.</summary>
        public string Placeholder
        {
            get => (string)GetValue(PlaceholderProperty);
            set => SetValue(PlaceholderProperty, value);
        }

        /// <summary>Tên thuộc tính của mục dùng làm chữ hiển thị (giống DisplayMemberPath của WPF); rỗng thì dùng <c>ToString()</c>.</summary>
        public string DisplayMemberPath
        {
            get => (string)GetValue(DisplayMemberPathProperty);
            set => SetValue(DisplayMemberPathProperty, value);
        }

        /// <summary>
        /// <see cref="Picker"/> bên trong (cho lớp con tuỳ biến).
        /// </summary>
        protected Picker InnerPicker { get; }

        /// <summary>Mở danh sách chọn (nếu nền tảng cho phép).</summary>
        public void Open() => InnerPicker.Focus();

        /// <inheritdoc />
        protected override void OnPropertyChanged(string? propertyName = null)
        {
            base.OnPropertyChanged(propertyName);

            if (propertyName == IsEnabledProperty.PropertyName && _border is not null)
            {
                _border.SetDynamicResource(BackgroundColorProperty, IsEnabled ? ThemeKeys.ControlBackground : ThemeKeys.ControlDisabledBackground);
                InnerPicker.SetDynamicResource(Picker.TextColorProperty, IsEnabled ? ThemeKeys.ControlForeground : ThemeKeys.ControlDisabledForeground);
            }
        }

        private void UpdateDisplayBinding()
        {
            string path = DisplayMemberPath;
            InnerPicker.ItemDisplayBinding = string.IsNullOrEmpty(path) ? null : new Binding(path);
        }

        private void OnPickerSelectedIndexChanged(object? _sender, EventArgs _e)
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// <see cref="Picker"/> dùng riêng trong <see cref="ComboBox"/>, để handler nền tảng nhận ra và bỏ viền/gạch chân gốc.
    /// </summary>
    internal sealed class ContellationPicker : Picker
    {
    }
}
