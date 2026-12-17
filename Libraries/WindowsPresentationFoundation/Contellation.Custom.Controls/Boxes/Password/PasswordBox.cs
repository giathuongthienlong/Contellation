using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Ô nhập mật khẩu của Contellation: che ký tự, nút hiện/ẩn mật khẩu, nút xóa, chữ gợi ý và biểu tượng
    /// (dùng chung <c>ui:Element.Icon</c>, <c>IconPlacement</c>, <c>Placeholder</c>, <c>PlaceholderEnabled</c> với <see cref="TextBox"/>).
    /// </summary>
    /// <remarks>
    /// Kế thừa <see cref="TextBox"/>: <c>Text</c> chứa chuỗi ký tự che (<see cref="PasswordChar"/>), còn mật khẩu thật nằm ở
    /// <see cref="Password"/>. <b>Lưu ý bảo mật:</b> <see cref="Password"/> là <see cref="string"/> thường (khác
    /// <see cref="System.Windows.Controls.PasswordBox"/> gốc dùng SecureString), nên mật khẩu tồn tại trong bộ nhớ và có thể bị
    /// binding/ViewModel giữ lại. Đổi lấy việc binding hai chiều dễ dùng; hãy xoá <see cref="Password"/> ngay khi xác thực xong.
    /// Hướng dẫn dùng: <c>Boxes/Password/Readme.md</c>.
    /// </remarks>
    public partial class PasswordBox : TextBox
    {
        /// <summary>
        /// Dùng style mặc định của chính <see cref="PasswordBox"/> (Themes/Generic.xaml) thay vì style của lớp cha.
        /// Tắt hoàn tác (Ctrl+Z) vì <c>Text</c> chỉ là chuỗi che, hoàn tác sẽ làm lệch mật khẩu thật.
        /// </summary>
        static PasswordBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(PasswordBox), new FrameworkPropertyMetadata(typeof(PasswordBox)));
            IsUndoEnabledProperty.OverrideMetadata(typeof(PasswordBox), new FrameworkPropertyMetadata(false));
        }

        private readonly PasswordHelper _passwordHelper;
        private bool _isUpdating;

        #region Dependency Properties

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="Password"/>.</summary>
        public static readonly DependencyProperty PasswordProperty =
            DependencyProperty.Register(nameof(Password), typeof(string),
                typeof(PasswordBox), new FrameworkPropertyMetadata(string.Empty,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnPasswordChanged));

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="PasswordChar"/>.</summary>
        public static readonly DependencyProperty PasswordCharProperty =
            DependencyProperty.Register(nameof(PasswordChar), typeof(char),
                typeof(PasswordBox), new PropertyMetadata('●', OnPasswordCharChanged));

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IsPasswordRevealed"/>.</summary>
        public static readonly DependencyProperty IsPasswordRevealedProperty =
            DependencyProperty.Register(nameof(IsPasswordRevealed), typeof(bool),
                typeof(PasswordBox), new PropertyMetadata(false, OnIsPasswordRevealedChanged));

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="RevealButtonEnabled"/>.</summary>
        public static readonly DependencyProperty RevealButtonEnabledProperty =
            DependencyProperty.Register(nameof(RevealButtonEnabled), typeof(bool),
                typeof(PasswordBox), new PropertyMetadata(true));

        /// <summary>Định danh sự kiện định tuyến <see cref="PasswordChanged"/>.</summary>
        public static readonly RoutedEvent PasswordChangedEvent =
            EventManager.RegisterRoutedEvent(nameof(PasswordChanged), RoutingStrategy.Bubble,
                typeof(RoutedEventHandler), typeof(PasswordBox));

        /// <summary>Mật khẩu thật (chuỗi thường). Binding hai chiều; <c>Text</c> chỉ chứa chuỗi ký tự che.</summary>
        /// <remarks>Xem lưu ý bảo mật ở phần mô tả lớp.</remarks>
        public string Password
        {
            get => (string)GetValue(PasswordProperty);
            set => SetValue(PasswordProperty, value);
        }

        /// <summary>Ký tự dùng để che mật khẩu. Mặc định <c>●</c>.</summary>
        public char PasswordChar
        {
            get => (char)GetValue(PasswordCharProperty);
            set => SetValue(PasswordCharProperty, value);
        }

        /// <summary>Đang hiện mật khẩu thật (<see langword="true"/>) hay che bằng <see cref="PasswordChar"/>. Có thể đặt/bind trực tiếp.</summary>
        public bool IsPasswordRevealed
        {
            get => (bool)GetValue(IsPasswordRevealedProperty);
            set => SetValue(IsPasswordRevealedProperty, value);
        }

        /// <summary>Hiện nút con mắt để hiện/ẩn mật khẩu. Mặc định <see langword="true"/>.</summary>
        public bool RevealButtonEnabled
        {
            get => (bool)GetValue(RevealButtonEnabledProperty);
            set => SetValue(RevealButtonEnabledProperty, value);
        }

        /// <summary>Phát mỗi khi <see cref="Password"/> thay đổi do người dùng gõ, dán hoặc xóa.</summary>
        public event RoutedEventHandler PasswordChanged
        {
            add => AddHandler(PasswordChangedEvent, value);
            remove => RemoveHandler(PasswordChangedEvent, value);
        }
        #endregion

        /// <summary>Lệnh đổi trạng thái hiện/ẩn mật khẩu (gắn với nút con mắt trong template).</summary>
        public static readonly RoutedCommand ToggleRevealCommand = new RoutedCommand("ToggleReveal", typeof(PasswordBox));

        /// <summary>Khởi tạo ô mật khẩu và đăng ký lệnh <see cref="ToggleRevealCommand"/>.</summary>
        public PasswordBox()
        {
            _passwordHelper = new PasswordHelper(this);
            CommandBindings.Add(new CommandBinding(ToggleRevealCommand, (s, e) => ToggleReveal()));
        }

        public bool IsSafeEnabled
        {
            get { return (bool)GetValue(IsSafeEnabledProperty); }
            set { SetValue(IsSafeEnabledProperty, value); }
        }
        public static readonly DependencyProperty IsSafeEnabledProperty = DependencyProperty.Register(nameof(IsSafeEnabled), typeof(bool),
            typeof(PasswordBox), new PropertyMetadata(true, OnIsSafeEnabledChanged));

        private static void OnIsSafeEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var p = (PasswordBox)d;
            p.SetCurrentValue(UnsafePasswordProperty, !(bool)e.NewValue ? p.Password : string.Empty);
        }

        public string UnsafePassword
        {
            get { return (string)GetValue(UnsafePasswordProperty); }
            set { SetValue(UnsafePasswordProperty, value); }
        }
        public static readonly DependencyProperty UnsafePasswordProperty = DependencyProperty.Register(nameof(UnsafePassword), typeof(string),
            typeof(PasswordBox), new FrameworkPropertyMetadata(default(string), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnUnsafePasswordChanged));

        private static void OnUnsafePasswordChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var p = (PasswordBox)d;
            if (!p.IsSafeEnabled)
            {
                p.Password = e.NewValue != null ? e.NewValue.ToString() : string.Empty;
            }
        }

        #region Event Handlers
        private static void OnPasswordChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PasswordBox pb) pb.SyncTextWithPassword();
        }

        private static void OnPasswordCharChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PasswordBox pb && !pb.IsPasswordRevealed)
                pb.UpdateMaskedText();
        }

        private static void OnIsPasswordRevealedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PasswordBox pb) pb.SyncTextWithPassword();
        }
        #endregion

        /// <inheritdoc />
        /// <remarks>
        /// Chữ hiện có được đối chiếu với <see cref="Password"/>: khi đang che thì cập nhật <see cref="Password"/> theo thay đổi
        /// rồi vẽ lại chuỗi che; vị trí con trỏ được giữ nguyên để gõ tiếp không bị nhảy về đầu.
        /// Chữ gợi ý và nút xóa dựa vào <c>Text</c> (rỗng khi chưa có mật khẩu) nên không cần xử lý riêng ở đây.
        /// </remarks>
        protected override void OnTextChanged(TextChangedEventArgs e)
        {
            if (_isUpdating)
            {
                base.OnTextChanged(e);
                return;
            }

            if (IsPasswordRevealed)
            {
                _isUpdating = true;
                SetCurrentValue(PasswordProperty, Text);
                _isUpdating = false;
            }
            else
            {
                int caret = CaretIndex;

                _isUpdating = true;
                string newPassword = _passwordHelper.GetNewPassword(e.Changes);
                SetCurrentValue(PasswordProperty, newPassword);

                string masked = new string(PasswordChar, newPassword?.Length ?? 0);
                SetCurrentValue(TextProperty, masked);
                _isUpdating = false;

                // Đặt Text làm con trỏ về đầu: trả về vị trí người dùng đang gõ.
                CaretIndex = Math.Min(caret, Text.Length);
            }

            RaiseEvent(new RoutedEventArgs(PasswordChangedEvent));

            base.OnTextChanged(e);
        }

        private void SyncTextWithPassword()
        {
            int caret = CaretIndex;

            _isUpdating = true;
            try
            {
                if (IsPasswordRevealed)
                {
                    SetCurrentValue(TextProperty, Password ?? string.Empty);
                }
                else
                {
                    SetCurrentValue(TextProperty, new string(PasswordChar, Password?.Length ?? 0));
                }
            }
            finally
            {
                _isUpdating = false;
            }

            CaretIndex = Math.Min(caret, Text.Length);
        }

        private void UpdateMaskedText()
        {
            int caret = CaretIndex;

            _isUpdating = true;
            SetCurrentValue(TextProperty, new string(PasswordChar, Password?.Length ?? 0));
            _isUpdating = false;

            CaretIndex = Math.Min(caret, Text.Length);
        }

        private void UpdateWithLock(Action action)
        {
            _isUpdating = true;
            try
            {
                action();
            }
            finally
            {
                _isUpdating = false;
            }
        }

        /// <inheritdoc />
        /// <remarks>Hỗ trợ tham số <c>"reveal"</c> để đổi hiện/ẩn mật khẩu; tham số khác (ví dụ <c>"clear"</c>) xử lý ở lớp cha.</remarks>
        protected override void OnTemplateButtonClick(string? parameter)
        {
            if (parameter == "reveal")
            {
                SetCurrentValue(IsPasswordRevealedProperty, !IsPasswordRevealed);
                Focus();
                CaretIndex = Text.Length;
            }
            else
            {
                base.OnTemplateButtonClick(parameter);
            }
        }

        /// <summary>Đổi hiện/ẩn mật khẩu, đưa focus về ô và đặt con trỏ ở cuối.</summary>
        public void ToggleReveal()
        {
            SetCurrentValue(IsPasswordRevealedProperty, !IsPasswordRevealed);

            // Force update display
            Dispatcher.BeginInvoke(new Action(() =>
            {
                SyncTextWithPassword();
                Focus();
                CaretIndex = Text.Length;
            }));
        }
    }
}
