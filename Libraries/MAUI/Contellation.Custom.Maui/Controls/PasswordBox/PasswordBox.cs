namespace Contellation.Custom.Maui.Controls
{
    /// <summary>
    /// Ô nhập mật khẩu Contellation cho MAUI (tương đương ui:PasswordBox của WPF):
    /// <see cref="Password"/> hai chiều và nút hiện/ẩn mật khẩu (<see cref="RevealButtonEnabled"/>).
    /// </summary>
    /// <remarks>
    /// <see cref="PasswordChar"/> mặc định là <c>'\0'</c>: dùng ký tự che của nền tảng (<see cref="Entry.IsPassword"/>).
    /// Đặt một ký tự (ví dụ <c>'●'</c>, giống mặc định của WPF) thì control tự che chữ bằng ký tự đó;
    /// khi ấy <see cref="TextBox.Text"/> là chuỗi đã che còn <see cref="Password"/> luôn là mật khẩu thật.
    /// Cách này suy ra phần chữ vừa sửa từ vị trí con trỏ nên cần thử trên thiết bị thật (đặc biệt khi dán/chọn cả đoạn).
    /// Không đặt <see cref="PasswordChar"/> thì <see cref="TextBox.Text"/> và <see cref="Password"/> luôn cùng giá trị.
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

        /// <summary>Định danh thuộc tính <see cref="PasswordChar"/>.</summary>
        public static readonly BindableProperty PasswordCharProperty = BindableProperty.Create(
            nameof(PasswordChar), typeof(char), typeof(PasswordBox), '\0',
            propertyChanged: (_bindable, _oldValue, _newValue) => ((PasswordBox)_bindable).UpdateReveal());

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

        /// <summary>
        /// Ký tự che mật khẩu (giống PasswordChar của WPF). <c>'\0'</c> (mặc định) là dùng ký tự che của nền tảng.
        /// </summary>
        public char PasswordChar
        {
            get => (char)GetValue(PasswordCharProperty);
            set => SetValue(PasswordCharProperty, value);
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
            if (_syncing)
            {
                base.OnTextPropertyChanged(_oldValue, _newValue);
                return;
            }

            string newText = _newValue ?? string.Empty;

            if (!UsesCustomChar)
            {
                _syncing = true;
                try { Password = newText; }
                finally { _syncing = false; }

                base.OnTextPropertyChanged(_oldValue, _newValue);
                return;
            }

            // Đang che bằng PasswordChar tự định nghĩa: suy ra mật khẩu thật từ phần chữ vừa sửa.
            int cursor = InnerEntry.IsFocused ? InnerEntry.CursorPosition : newText.Length;
            string real = ComputeRealPassword(Password ?? string.Empty, newText, cursor);
            string shown = new string(PasswordChar, real.Length);

            _syncing = true;
            try
            {
                Password = real;
                if (shown != newText)
                {
                    // Lần gán Text này phát TextChanged (kèm UpdateButtons) qua nhánh _syncing ở trên.
                    Text = shown;
                }
            }
            finally
            {
                _syncing = false;
            }

            if (shown == newText)
            {
                base.OnTextPropertyChanged(_oldValue, _newValue);
            }
            else
            {
                int caret = Math.Min(shown.Length, Math.Max(0, cursor));
                Dispatcher.Dispatch(() =>
                {
                    if (InnerEntry.IsFocused) { InnerEntry.CursorPosition = caret; }
                });
            }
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

            RefreshDisplay();
        }

        private bool UsesCustomChar => PasswordChar != '\0' && !IsPasswordRevealed;

        /// <summary>Đặt lại <see cref="TextBox.Text"/> cho khớp mật khẩu thật (che hoặc hiện).</summary>
        private void RefreshDisplay()
        {
            string shown = UsesCustomChar ? new string(PasswordChar, (Password ?? string.Empty).Length) : Password ?? string.Empty;
            if (Text == shown) { return; }

            bool wasSyncing = _syncing;
            _syncing = true;
            try { Text = shown; }
            finally { _syncing = wasSyncing; }
        }

        /// <summary>
        /// Tính mật khẩu thật sau khi chữ đã che đổi từ <paramref name="_real"/> thành <paramref name="_newDisplay"/>,
        /// dựa trên vị trí con trỏ <paramref name="_cursor"/> (phần sau con trỏ coi như không đổi).
        /// </summary>
        private string ComputeRealPassword(string _real, string _newDisplay, int _cursor)
        {
            int oldLength = _real.Length;
            int newLength = _newDisplay.Length;
            if (_cursor < 0 || _cursor > newLength) { _cursor = newLength; }

            int suffix = Math.Min(newLength - _cursor, oldLength);
            int maxPrefix = Math.Min(_cursor, oldLength - suffix);
            int prefix = 0;
            while (prefix < maxPrefix && _newDisplay[prefix] == PasswordChar) { prefix++; }

            string inserted = _newDisplay.Substring(prefix, _cursor - prefix);
            return _real.Substring(0, prefix) + inserted + _real.Substring(oldLength - suffix);
        }

        private void UpdateReveal()
        {
            InnerEntry.IsPassword = !IsPasswordRevealed && PasswordChar == '\0';
            RefreshDisplay();

            if (_revealButton is not null)
            {
                _revealButton.Opacity = IsPasswordRevealed ? 1d : 0.6d;
            }
        }
    }
}
