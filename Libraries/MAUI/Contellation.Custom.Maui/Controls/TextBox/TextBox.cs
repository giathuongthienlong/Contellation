using Contellation.Custom.Core.Themes;
using System.ComponentModel;

namespace Contellation.Custom.Maui.Controls
{
    /// <summary>
    /// Ô nhập văn bản Contellation cho MAUI (tương đương ui:TextBox của WPF): có <see cref="Placeholder"/>
    /// và nút xoá (<see cref="ClearButtonEnabled"/>), viền đổi màu khi có focus.
    /// </summary>
    /// <remarks>
    /// Dựng từ <see cref="Border"/> + <see cref="Entry"/> + nút xoá, chỉ dùng control chuẩn của MAUI
    /// nên chạy trên mọi nền tảng mà không cần handler riêng. Màu lấy theo <see cref="ThemeKeys"/> (DynamicResource).<br/>
    /// Mặt nạ nhập liệu (<see cref="Mask"/>, <see cref="PromptChar"/>) dùng <see cref="MaskedTextProvider"/> giống WPF:
    /// chữ gõ vào được lọc và định dạng lại mỗi khi <see cref="Text"/> đổi (ký tự không hợp lệ bị bỏ qua).
    /// Ký tự cố định nằm đầu mặt nạ (ví dụ <c>"+84 "</c>) được bỏ qua theo vị trí; ký tự cố định ở giữa/cuối bị bỏ qua nếu người dùng gõ trùng.
    /// </remarks>
    public class TextBox : ContentView
    {
        /// <summary>Định danh thuộc tính <see cref="Text"/> (mặc định hai chiều).</summary>
        public static readonly BindableProperty TextProperty = BindableProperty.Create(
            nameof(Text), typeof(string), typeof(TextBox), string.Empty, BindingMode.TwoWay,
            propertyChanged: (_bindable, _oldValue, _newValue) => ((TextBox)_bindable).OnTextPropertyChanged((string?)_oldValue, (string?)_newValue));

        /// <summary>Định danh thuộc tính <see cref="Placeholder"/>.</summary>
        public static readonly BindableProperty PlaceholderProperty = BindableProperty.Create(
            nameof(Placeholder), typeof(string), typeof(TextBox), string.Empty);

        /// <summary>Định danh thuộc tính <see cref="ClearButtonEnabled"/>.</summary>
        public static readonly BindableProperty ClearButtonEnabledProperty = BindableProperty.Create(
            nameof(ClearButtonEnabled), typeof(bool), typeof(TextBox), true,
            propertyChanged: (_bindable, _oldValue, _newValue) => ((TextBox)_bindable).UpdateButtons());

        /// <summary>Định danh thuộc tính <see cref="IsReadOnly"/>.</summary>
        public static readonly BindableProperty IsReadOnlyProperty = BindableProperty.Create(
            nameof(IsReadOnly), typeof(bool), typeof(TextBox), false,
            propertyChanged: (_bindable, _oldValue, _newValue) => ((TextBox)_bindable).UpdateButtons());

        /// <summary>Định danh thuộc tính <see cref="MaxLength"/>.</summary>
        public static readonly BindableProperty MaxLengthProperty = BindableProperty.Create(
            nameof(MaxLength), typeof(int), typeof(TextBox), int.MaxValue);

        /// <summary>Định danh thuộc tính <see cref="Keyboard"/>.</summary>
        public static readonly BindableProperty KeyboardProperty = BindableProperty.Create(
            nameof(Keyboard), typeof(Keyboard), typeof(TextBox), Keyboard.Default);

        /// <summary>Định danh thuộc tính <see cref="Mask"/>.</summary>
        public static readonly BindableProperty MaskProperty = BindableProperty.Create(
            nameof(Mask), typeof(string), typeof(TextBox), string.Empty,
            propertyChanged: (_bindable, _oldValue, _newValue) => ((TextBox)_bindable).RefreshMask());

        /// <summary>Định danh thuộc tính <see cref="PromptChar"/>.</summary>
        public static readonly BindableProperty PromptCharProperty = BindableProperty.Create(
            nameof(PromptChar), typeof(char), typeof(TextBox), ' ',
            propertyChanged: (_bindable, _oldValue, _newValue) => ((TextBox)_bindable).RefreshMask());

        private readonly Border _border;
        private MaskedTextProvider? _maskProvider;
        private HashSet<char> _maskFixedChars = new();
        private string _maskLeading = string.Empty;
        private bool _applyingMask;
        private readonly Microsoft.Maui.Controls.Button _clearButton;

        /// <summary>
        /// Tạo ô nhập với giao diện mặc định của Contellation.
        /// </summary>
        public TextBox()
        {
            InnerEntry = new Entry { VerticalOptions = LayoutOptions.Center };
            InnerEntry.SetBinding(Entry.TextProperty, new Binding(nameof(Text), BindingMode.TwoWay, source: this));
            InnerEntry.SetBinding(Entry.PlaceholderProperty, new Binding(nameof(Placeholder), source: this));
            InnerEntry.SetBinding(Entry.IsReadOnlyProperty, new Binding(nameof(IsReadOnly), source: this));
            InnerEntry.SetBinding(Entry.MaxLengthProperty, new Binding(nameof(MaxLength), source: this));
            InnerEntry.SetBinding(InputView.KeyboardProperty, new Binding(nameof(Keyboard), source: this));
            InnerEntry.SetDynamicResource(Entry.TextColorProperty, ThemeKeys.ControlForeground);
            InnerEntry.SetDynamicResource(Entry.PlaceholderColorProperty, ThemeKeys.ControlPlaceholderForeground);
            InnerEntry.SetDynamicResource(Entry.FontSizeProperty, ThemeKeys.ControlFontSize);
            InnerEntry.Focused += OnEntryFocusChanged;
            InnerEntry.Unfocused += OnEntryFocusChanged;
            InnerEntry.Completed += OnEntryCompleted;

            _clearButton = CreateIconButton("✕", "Xoá");
            _clearButton.Clicked += (_sender, _e) => OnClearButtonClick();

            TrailingButtons = new HorizontalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center };
            TrailingButtons.Children.Add(_clearButton);

            var grid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 4
            };
            grid.Add(InnerEntry, 0, 0);
            grid.Add(TrailingButtons, 1, 0);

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
            UpdateButtons();
        }

        /// <summary>Xảy ra khi <see cref="Text"/> thay đổi.</summary>
        public event EventHandler<TextChangedEventArgs>? TextChanged;

        /// <summary>Xảy ra khi người dùng nhấn Enter / Done.</summary>
        public event EventHandler? Completed;

        /// <summary>Nội dung văn bản (mặc định hai chiều).</summary>
        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        /// <summary>Chữ gợi ý khi ô trống (tương đương ui:Element.Placeholder của WPF).</summary>
        public string Placeholder
        {
            get => (string)GetValue(PlaceholderProperty);
            set => SetValue(PlaceholderProperty, value);
        }

        /// <summary>Cho phép hiện nút xoá khi có chữ (mặc định <c>true</c>, giống WPF).</summary>
        public bool ClearButtonEnabled
        {
            get => (bool)GetValue(ClearButtonEnabledProperty);
            set => SetValue(ClearButtonEnabledProperty, value);
        }

        /// <summary>Chỉ đọc.</summary>
        public bool IsReadOnly
        {
            get => (bool)GetValue(IsReadOnlyProperty);
            set => SetValue(IsReadOnlyProperty, value);
        }

        /// <summary>Số ký tự tối đa.</summary>
        public int MaxLength
        {
            get => (int)GetValue(MaxLengthProperty);
            set => SetValue(MaxLengthProperty, value);
        }

        /// <summary>Bàn phím ảo dùng cho ô nhập.</summary>
        public Keyboard Keyboard
        {
            get => (Keyboard)GetValue(KeyboardProperty);
            set => SetValue(KeyboardProperty, value);
        }

        /// <summary>
        /// Mặt nạ nhập liệu theo cú pháp <see cref="MaskedTextProvider"/> (ví dụ <c>"(999) 000-0000"</c>, <c>"00/00/0000"</c>);
        /// rỗng (mặc định) là tắt. Khi bật, <see cref="Text"/> luôn là chuỗi đã định dạng (kèm <see cref="PromptChar"/> ở ô còn trống).
        /// </summary>
        public string Mask
        {
            get => (string)GetValue(MaskProperty);
            set => SetValue(MaskProperty, value);
        }

        /// <summary>Ký tự nhắc ở vị trí chưa nhập của <see cref="Mask"/> (mặc định khoảng trắng).</summary>
        public char PromptChar
        {
            get => (char)GetValue(PromptCharProperty);
            set => SetValue(PromptCharProperty, value);
        }

        /// <summary>Phần chữ người dùng nhập, không gồm ký tự cố định và <see cref="PromptChar"/> của <see cref="Mask"/>; không có mặt nạ thì bằng <see cref="Text"/>.</summary>
        public string UnmaskedText
        {
            get
            {
                if (_maskProvider is null) { return Text; }

                MaskedTextProvider provider = BuildMaskedText(Text, out _, out _);
                return provider.ToString(false, false, false, 0, provider.Length);
            }
        }

        /// <summary><c>true</c> khi ô nhập bên trong đang có focus.</summary>
        public bool IsEntryFocused => InnerEntry.IsFocused;

        /// <summary>Ô nhập <see cref="Entry"/> bên trong (cho lớp con tuỳ biến).</summary>
        protected Entry InnerEntry { get; }

        /// <summary>Vùng chứa các nút bên phải (nút xoá; lớp con thêm nút riêng, ví dụ hiện mật khẩu).</summary>
        protected HorizontalStackLayout TrailingButtons { get; }

        /// <summary>Đặt focus vào ô nhập.</summary>
        public new bool Focus() => InnerEntry.Focus();

        /// <summary>
        /// Xử lý khi bấm nút xoá: xoá <see cref="Text"/> và giữ focus.
        /// </summary>
        protected virtual void OnClearButtonClick()
        {
            Text = string.Empty;
            InnerEntry.Focus();
        }

        /// <summary>
        /// Gọi khi <see cref="Text"/> đổi; mặc định cập nhật nút và phát <see cref="TextChanged"/>.
        /// </summary>
        protected virtual void OnTextPropertyChanged(string? _oldValue, string? _newValue)
        {
            if (_maskProvider is not null && !_applyingMask && ApplyMask(_newValue ?? string.Empty))
            {
                // Text vừa được định dạng lại: lần đổi Text tiếp theo sẽ cập nhật nút và phát TextChanged.
                return;
            }

            UpdateButtons();
            TextChanged?.Invoke(this, new TextChangedEventArgs(_oldValue, _newValue));
        }

        /// <summary>
        /// Gọi khi người dùng nhấn Enter / Done; mặc định phát <see cref="Completed"/>.
        /// </summary>
        protected virtual void OnCompleted()
        {
            Completed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Gọi khi ô nhập mất focus.
        /// </summary>
        protected virtual void OnEntryUnfocused() { }

        /// <summary>
        /// Cập nhật hiển thị nút xoá (và nút của lớp con).
        /// </summary>
        protected virtual void UpdateButtons()
        {
            if (_clearButton is null) { return; }

            _clearButton.IsVisible = ClearButtonEnabled && !IsReadOnly && IsEnabled && !string.IsNullOrEmpty(Text);
        }

        /// <inheritdoc />
        protected override void OnPropertyChanged(string? propertyName = null)
        {
            base.OnPropertyChanged(propertyName);

            if (propertyName == IsEnabledProperty.PropertyName && _border is not null)
            {
                _border.SetDynamicResource(BackgroundColorProperty, IsEnabled ? ThemeKeys.ControlBackground : ThemeKeys.ControlDisabledBackground);
                InnerEntry.SetDynamicResource(Entry.TextColorProperty, IsEnabled ? ThemeKeys.ControlForeground : ThemeKeys.ControlDisabledForeground);
                UpdateButtons();
            }
        }

        /// <summary>
        /// Tạo nút biểu tượng nhỏ, nền trong suốt, màu chữ phụ theo chủ đề.
        /// </summary>
        protected static Microsoft.Maui.Controls.Button CreateIconButton(string _text, string _description)
        {
            var button = new Microsoft.Maui.Controls.Button
            {
                Text = _text,
                BackgroundColor = Colors.Transparent,
                BorderWidth = 0,
                Padding = new Thickness(6, 0),
                MinimumWidthRequest = 32,
                MinimumHeightRequest = 32,
                VerticalOptions = LayoutOptions.Center
            };
            button.SetDynamicResource(Microsoft.Maui.Controls.Button.TextColorProperty, ThemeKeys.ControlForegroundSecondary);
            SemanticProperties.SetDescription(button, _description);
            return button;
        }

        private void RefreshMask()
        {
            string mask = Mask ?? string.Empty;
            if (mask.Length == 0)
            {
                _maskProvider = null;
                _maskFixedChars = new HashSet<char>();
                _maskLeading = string.Empty;
                return;
            }

            var provider = new MaskedTextProvider(mask, System.Globalization.CultureInfo.InvariantCulture) { PromptChar = PromptChar };
            var fixedChars = new HashSet<char> { PromptChar };
            string display = provider.ToDisplayString();
            int firstEdit = provider.FindEditPositionFrom(0, true);
            int leading = firstEdit < 0 ? 0 : firstEdit;
            for (int i = leading; i < provider.Length; i++)
            {
                if (!provider.IsEditPosition(i)) { fixedChars.Add(display[i]); }
            }

            _maskProvider = provider;
            _maskLeading = display.Substring(0, leading);
            _maskFixedChars = fixedChars;
            ApplyMask(Text ?? string.Empty);
        }

        /// <summary>Định dạng lại <paramref name="_text"/> theo mặt nạ; trả về <c>true</c> nếu đã đổi <see cref="Text"/>.</summary>
        private bool ApplyMask(string _text)
        {
            if (_maskProvider is null) { return false; }

            int cursor = InnerEntry.IsFocused ? InnerEntry.CursorPosition : _text.Length;
            MaskedTextProvider provider = BuildMaskedText(_text, out int rawBeforeCursor, out List<int> acceptedPositions, cursor);

            string formatted = acceptedPositions.Count == 0 ? string.Empty : provider.ToDisplayString();
            if (formatted == _text) { return false; }

            int caret = formatted.Length;
            if (acceptedPositions.Count > 0)
            {
                int k = Math.Min(rawBeforeCursor, acceptedPositions.Count);
                if (k == 0)
                {
                    caret = Math.Max(0, provider.FindEditPositionFrom(0, true));
                }
                else
                {
                    caret = acceptedPositions[k - 1] + 1;
                    if (k == acceptedPositions.Count)
                    {
                        int next = provider.FindEditPositionFrom(caret, true);
                        if (next >= 0) { caret = next; }
                    }
                }
            }

            _applyingMask = true;
            try
            {
                Text = formatted;
            }
            finally
            {
                _applyingMask = false;
            }

            int finalCaret = Math.Min(caret, formatted.Length);
            Dispatcher.Dispatch(() =>
            {
                if (InnerEntry.IsFocused) { InnerEntry.CursorPosition = finalCaret; }
            });
            return true;
        }

        private MaskedTextProvider BuildMaskedText(string _text, out int _rawBeforeCursor, out List<int> _acceptedPositions, int _cursor = int.MaxValue)
        {
            var provider = (MaskedTextProvider)_maskProvider!.Clone();
            provider.Clear();
            _rawBeforeCursor = 0;
            _acceptedPositions = new List<int>();

            int start = _maskLeading.Length > 0 && _text.StartsWith(_maskLeading, StringComparison.Ordinal) ? _maskLeading.Length : 0;
            for (int i = start; i < _text.Length; i++)
            {
                char c = _text[i];
                if (_maskFixedChars.Contains(c)) { continue; }

                if (provider.Add(c))
                {
                    _acceptedPositions.Add(provider.LastAssignedPosition);
                    if (i < _cursor) { _rawBeforeCursor++; }
                }
            }

            return provider;
        }

        private void OnEntryFocusChanged(object? _sender, FocusEventArgs _e)
        {
            _border.SetDynamicResource(Border.StrokeProperty, _e.IsFocused ? ThemeKeys.ControlBorderBrushFocused : ThemeKeys.ControlBorderBrush);

            if (!_e.IsFocused)
            {
                OnEntryUnfocused();
            }
        }

        private void OnEntryCompleted(object? _sender, EventArgs _e) => OnCompleted();
    }
}
