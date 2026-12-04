namespace Contellation.Custom.Maui.Controls
{
    /// <summary>
    /// Ô nhập mật khẩu Contellation cho MAUI (tương đương ui:PasswordBox của WPF):
    /// <see cref="Password"/> hai chiều và nút hiện/ẩn mật khẩu (<see cref="RevealButtonEnabled"/>).
    /// </summary>
    /// <remarks>
    /// Khác WPF: MAUI không cho đổi ký tự che (PasswordChar) - nền tảng tự quyết định.
    /// <see cref="TextBox.Text"/> và <see cref="Password"/> luôn cùng giá trị.
    /// </remarks>
    public class PasswordBox : TextBox
    {
        /// <summary>Định danh thuộc tính <see cref="Password"/> (mặc định hai chiều).</summary>
        public static readonly BindableProperty PasswordProperty = BindableProperty.Create(
            nameof(Password), typeof(string), typeof(PasswordBox), string.Empty, BindingMode.TwoWay,
            propertyChanged: (_bindable, _oldValue, _newValue) => ((PasswordBox)_bindable).OnPasswordPropertyChanged((string?)_newValue));

        /// <summary>Định danh thuộc tính <see cref="IsPasswordRevealed"/> (mặc định hai chiều).</summary>
        public static readonly BindableProperty IsPasswordRevealedProperty = BindableProperty.Create(
            nameof(IsPasswordRevealed), typeof(bool), typeof(PasswordBox), false, BindingMode.TwoWay,
            propertyChanged: (_bindable, _oldValue, _newValue) => ((PasswordBox)_bindable).UpdateReveal());

        /// <summary>Định danh thuộc tính <see cref="RevealButtonEnabled"/>.</summary>
        public static readonly BindableProperty RevealButtonEnabledProperty = BindableProperty.Create(
            nameof(RevealButtonEnabled), typeof(bool), typeof(PasswordBox), true,
            propertyChanged: (_bindable, _oldValue, _newValue) => ((PasswordBox)_bindable).UpdateButtons());

        private readonly Microsoft.Maui.Controls.Button _revealButton;
        private bool _syncing;

        /// <summary>
        /// Tạo ô nhập mật khẩu (mặc định không hiện nút xoá, có nút hiện mật khẩu).
        /// </summary>
        public PasswordBox()
        {
            _revealButton = CreateIconButton("👁", "Hiện/ẩn mật khẩu");
            _revealButton.Clicked += (_sender, _e) => IsPasswordRevealed = !IsPasswordRevealed;
            TrailingButtons.Children.Add(_revealButton);

            ClearButtonEnabled = false;
            UpdateReveal();
            UpdateButtons();
        }

        /// <summary>Mật khẩu (mặc định hai chiều).</summary>
        public string Password
        {
            get => (string)GetValue(PasswordProperty);
            set => SetValue(PasswordProperty, value);
        }

        /// <summary>Đang hiện mật khẩu dạng chữ thường.</summary>
        public bool IsPasswordRevealed
        {
            get => (bool)GetValue(IsPasswordRevealedProperty);
            set => SetValue(IsPasswordRevealedProperty, value);
        }

        /// <summary>Cho phép hiện nút hiện/ẩn mật khẩu (mặc định <c>true</c>, giống WPF).</summary>
        public bool RevealButtonEnabled
        {
            get => (bool)GetValue(RevealButtonEnabledProperty);
            set => SetValue(RevealButtonEnabledProperty, value);
        }

        /// <inheritdoc />
        protected override void OnTextPropertyChanged(string? _oldValue, string? _newValue)
        {
            if (!_syncing)
            {
                _syncing = true;
                Password = _newValue ?? string.Empty;
                _syncing = false;
            }

            base.OnTextPropertyChanged(_oldValue, _newValue);
        }

        /// <inheritdoc />
        protected override void UpdateButtons()
        {
            base.UpdateButtons();

            if (_revealButton is null) { return; }

            _revealButton.IsVisible = RevealButtonEnabled && IsEnabled;
        }

        private void OnPasswordPropertyChanged(string? _newValue)
        {
            if (_syncing) { return; }

            _syncing = true;
            Text = _newValue ?? string.Empty;
            _syncing = false;
        }

        private void UpdateReveal()
        {
            InnerEntry.IsPassword = !IsPasswordRevealed;

            if (_revealButton is not null)
            {
                _revealButton.Opacity = IsPasswordRevealed ? 1d : 0.6d;
            }
        }
    }
}
