using Contellation.Custom.Enums;
using Contellation.Custom.Extensions.Inputs;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Ô nhập văn bản của Contellation: chữ gợi ý và biểu tượng (qua <see cref="Element"/>),
    /// nút xóa, và nhập theo mặt nạ (<see cref="Mask"/>).
    /// </summary>
    /// <remarks>
    /// Trong XAML dùng tiền tố <c>ui:</c> để không nhầm với <see cref="System.Windows.Controls.TextBox"/>.
    /// Placeholder / Icon xem <c>Attachs/ReadMe.md</c>. Hướng dẫn dùng: <c>Boxes/Text/Readme.md</c>.
    /// <c>Text</c> kế thừa từ WPF, mặc định binding hai chiều.
    /// </remarks>
    public class TextBox : System.Windows.Controls.TextBox
    {
        /// <summary>
        /// Dùng style mặc định của chính <see cref="TextBox"/> (Themes/Generic.xaml) thay vì style của lớp cha.
        /// </summary>
        static TextBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(TextBox), new FrameworkPropertyMetadata(typeof(TextBox)));
        }

        #region Dependency Properties

        /// <summary>
        /// Cho phép hiện nút xóa nội dung (biểu tượng <c>fa:Xmark</c>) khi ô đang có focus và có chữ.
        /// </summary>
        /// <remarks>Mặc định <see langword="true"/>. Nút thực tế chỉ hiện khi <see cref="ShowClearButton"/> cũng là <see langword="true"/>.</remarks>
        public bool ClearButtonEnabled
        {
            get { return (bool)GetValue(ClearButtonEnabledProperty); }
            set { SetValue(ClearButtonEnabledProperty, value); }
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="ClearButtonEnabled"/>.</summary>
        public static readonly DependencyProperty ClearButtonEnabledProperty = DependencyProperty.Register(nameof(ClearButtonEnabled), typeof(bool),
            typeof(TextBox), new PropertyMetadata(true));

        /// <summary>
        /// Trạng thái hiện nút xóa (chỉ đọc từ bên ngoài). Được cập nhật khi focus hoặc nội dung thay đổi.
        /// </summary>
        /// <remarks>Mặc định <see langword="false"/>. <c>true</c> khi <see cref="ClearButtonEnabled"/>, ô đang có focus bàn phím và <c>Text</c> không rỗng.</remarks>
        public bool ShowClearButton
        {
            get { return (bool)GetValue(ShowClearButtonProperty); }
            protected set { SetValue(ShowClearButtonProperty, value); }
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="ShowClearButton"/>.</summary>
        public static readonly DependencyProperty ShowClearButtonProperty = DependencyProperty.Register(nameof(ShowClearButton), typeof(bool),
            typeof(TextBox), new PropertyMetadata(false));

        #endregion

        /// <summary>
        /// Bật chế độ chọn văn bản (template gọn, nền trong suốt, luôn chỉ đọc).
        /// </summary>
        /// <remarks>Mặc định <see langword="false"/>. Khi <see langword="true"/>, style chuyển sang template chỉ để chọn/sao chép chữ.</remarks>
        public bool IsTextSelectionEnabled
        {
            get { return (bool)GetValue(IsTextSelectionEnabledProperty); }
            set { SetValue(IsTextSelectionEnabledProperty, value); }
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IsTextSelectionEnabled"/>.</summary>
        public static readonly DependencyProperty IsTextSelectionEnabledProperty = DependencyProperty.Register(nameof(IsTextSelectionEnabled), typeof(bool),
            typeof(TextBox), new PropertyMetadata(false));

        /// <summary>
        /// Lệnh do các nút trong template gọi (hiện tại: tham số <c>"clear"</c> để xóa nội dung).
        /// </summary>
        /// <remarks>Được gán trong hàm tạo. Không gán từ XAML.</remarks>
        public IRelayCommand TemplateButtonCommand => (IRelayCommand)GetValue(TemplateButtonCommandProperty);

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="TemplateButtonCommand"/>.</summary>
        public static readonly DependencyProperty TemplateButtonCommandProperty = DependencyProperty.Register(nameof(TemplateButtonCommand), typeof(IRelayCommand),
            typeof(TextBox), new PropertyMetadata(null));

        #region Masked Input
        /// <summary>
        /// Mặt nạ nhập liệu, ví dụ <c>(###) ### ####</c>, <c>##/##/####</c>.
        /// Ký tự <c>#</c> là chỗ nhập; các ký tự khác là cố định.
        /// </summary>
        /// <remarks>Mặc định chuỗi rỗng (không dùng mặt nạ). Khi có mặt nạ, nhập/xóa được xử lý qua <c>MaskedTextProvider</c>.</remarks>
        public string Mask
        {
            get => (string)GetValue(MaskProperty);
            set => SetValue(MaskProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="Mask"/>.</summary>
        public static readonly DependencyProperty MaskProperty =
            DependencyProperty.Register(nameof(Mask), typeof(string),
                typeof(TextBox), new PropertyMetadata(string.Empty, OnMaskChanged));

        /// <summary>
        /// Ký tự thay thế vị trí chưa nhập trong mặt nạ (ví dụ <c>'_'</c> để hiện <c>__/__/____</c>).
        /// </summary>
        /// <remarks>Mặc định khoảng trắng <c>' '</c>.</remarks>
        public char PromptChar
        {
            get => (char)GetValue(PromptCharProperty);
            set => SetValue(PromptCharProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="PromptChar"/>.</summary>
        public static readonly DependencyProperty PromptCharProperty =
            DependencyProperty.Register(nameof(PromptChar), typeof(char),
                typeof(TextBox), new PropertyMetadata(' ', OnMaskChanged));

        /// <summary>
        /// Bộ lọc ký tự đầu vào khi dùng mặt nạ: <c>Any</c>, <c>Number</c>, <c>UNumber</c>, <c>Decimal</c>, <c>UDecimal</c>.
        /// </summary>
        /// <remarks>Mặc định <see cref="TextBoxMaskedFilterType.Any"/>.</remarks>
        public TextBoxMaskedFilterType Filter
        {
            get => (TextBoxMaskedFilterType)GetValue(FilterProperty);
            set => SetValue(FilterProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="Filter"/>.</summary>
        public static readonly DependencyProperty FilterProperty =
            DependencyProperty.Register(nameof(Filter), typeof(TextBoxMaskedFilterType),
                typeof(TextBox), new PropertyMetadata(TextBoxMaskedFilterType.Any, OnMaskChanged));

        private MaskedTextProvider? _maskProvider;
        private string _lastMask = string.Empty;

        #endregion

        /// <summary>Khởi tạo ô nhập và gán <see cref="TemplateButtonCommand"/>.</summary>
        public TextBox()
        {
            SetValue(TemplateButtonCommandProperty, new RelayCommand<string>(OnTemplateButtonClick));
        }

        private static void OnMaskChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TextBox tb) tb.RefreshMaskProvider();
        }

        private void RefreshMaskProvider()
        {
            _maskProvider = string.IsNullOrEmpty(Mask)
                 ? null
                 : new MaskedTextProvider(Mask) { PromptChar = PromptChar };
        }

        /// <inheritdoc />
        protected override void OnTextChanged(TextChangedEventArgs e)
        {
            base.OnTextChanged(e);
            UpdateStates();
        }

        /// <inheritdoc />
        /// <remarks>Đặt con trỏ ở cuối chữ rồi cập nhật trạng thái nút xóa.</remarks>
        protected override void OnGotFocus(RoutedEventArgs e)
        {
            base.OnGotFocus(e);
            CaretIndex = Text.Length;
            UpdateStates();
        }

        /// <inheritdoc />
        protected override void OnLostFocus(RoutedEventArgs e)
        {
            base.OnLostFocus(e);
            UpdateStates();
        }

        private void UpdateStates()
        {
            bool shouldShowClear = ClearButtonEnabled && IsKeyboardFocusWithin && !string.IsNullOrEmpty(Text);
            SetValue(ShowClearButtonProperty, shouldShowClear);
        }


        /// <summary>Xóa nội dung ô nhập và trả focus về ô.</summary>
        protected virtual void OnClearButtonClick()
        {
            SetCurrentValue(TextProperty, string.Empty);
            Focus();
        }

        /// <summary>Xử lý lệnh từ nút trong template.</summary>
        /// <param name="parameter">Hiện hỗ trợ <c>"clear"</c> để gọi <see cref="OnClearButtonClick"/>.</param>
        protected virtual void OnTemplateButtonClick(string? parameter)
        {
            Debug.WriteLine($"INFO: {typeof(TextBox)} button clicked", "Contellation.Custom.Controls.TextBox");
            
            if (parameter == "clear")
                OnClearButtonClick();
        }

        // ==================== MASKED INPUT LOGIC ====================
        /// <inheritdoc />
        /// <remarks>Khi có <see cref="Mask"/>, chèn ký tự qua mặt nạ và đánh dấu đã xử lý.</remarks>
        protected override void OnPreviewTextInput(TextCompositionEventArgs e)
        {
            if (IsReadOnly || string.IsNullOrEmpty(Mask) || _maskProvider == null)
            {
                base.OnPreviewTextInput(e);
                return;
            }

            int position = SelectionStart;
            bool success = _maskProvider.InsertAt(e.Text, position);

            if (success)
            {
                Text = _maskProvider.ToDisplayString();
                SelectionStart = GetSafeEditPosition(position + 1);
            }

            e.Handled = true;
        }

        /// <inheritdoc />
        /// <remarks>Khi có <see cref="Mask"/>, Backspace và Delete xóa tại vị trí nhập của mặt nạ.</remarks>
        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (string.IsNullOrEmpty(Mask) || _maskProvider == null)
            {
                base.OnPreviewKeyDown(e);
                return;
            }

            int position = SelectionStart;

            switch (e.Key)
            {
                case Key.Back when position > 0:
                    position--;
                    if (_maskProvider.RemoveAt(position))
                    {
                        Text = _maskProvider.ToDisplayString();
                        SelectionStart = GetSafeEditPosition(position);
                    }
                    e.Handled = true;
                    break;

                case Key.Delete when position < Text.Length:
                    if (_maskProvider.RemoveAt(position))
                    {
                        Text = _maskProvider.ToDisplayString();
                        SelectionStart = GetSafeEditPosition(position);
                    }
                    e.Handled = true;
                    break;
            }

            base.OnPreviewKeyDown(e);
        }

        private int GetSafeEditPosition(int startPosition)
        {
            if (_maskProvider == null)
                return Math.Max(0, startPosition);

            int pos = _maskProvider.FindEditPositionFrom(startPosition, true);
            return pos >= 0 ? pos : _maskProvider.FindEditPositionFrom(0, true);
        }
    }
}
