// Thêm mới: Dùng kiểu sự kiện thay đổi ngày của System.Windows.Controls.
using System.Windows.Controls;
using Contellation.Custom.Extensions.Inputs;
using System.Diagnostics;
using System.Globalization;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
// Thêm mới: Lập lịch định dạng lại ngày sau khi WPF cập nhật xong ô nhập.
using System.Windows.Threading;

namespace Contellation.Custom.Controls
{
    // Thêm mới: Mô tả control bằng tiếng Việt theo quy ước thư viện.
    /// <summary>Ô chọn ngày, hiển thị và nhập theo định dạng Việt Nam dd/MM/yyyy.</summary>
    [TemplatePart(Name = ElementTextBox, Type = typeof(DatePickerTextBox))]
    public class DatePicker : System.Windows.Controls.DatePicker
    {
        /// <summary>
        /// Dùng style mặc định của chính <see cref="DatePicker"/> (Themes/Generic.xaml) thay vì style của lớp cha.
        /// </summary>
        static DatePicker()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(DatePicker), new FrameworkPropertyMetadata(typeof(DatePicker)));
        }

        private const string ElementTextBox = "PART_TextBox";

        // Sửa: Dùng TextBox gốc của WPF; tên TextBox trong namespace này là control tùy chỉnh nên phép ép kiểu trước đây trả về null.
        private System.Windows.Controls.TextBox _textBox = null!;
        // Thêm mới: Tránh gọi lặp khi chính control đang ghi lại chuỗi ngày.
        private bool _isNormalizingText;

        /// <summary> 
        /// Gets the command triggered when clicking the button. 
        /// </summary>
        public IRelayCommand TemplateButtonCommand => (IRelayCommand)GetValue(TemplateButtonCommandProperty);
        public static readonly DependencyProperty TemplateButtonCommandProperty = DependencyProperty.Register(nameof(TemplateButtonCommand), typeof(IRelayCommand),
            typeof(DatePicker), new PropertyMetadata(null));

        /// <summary> 
        /// Gets or sets numbers pattern. 
        /// </summary>
        public string PlaceholderText
        {
            get { return (string)GetValue(PlaceholderTextProperty); }
            set { SetValue(PlaceholderTextProperty, value); }
        }
        public static readonly DependencyProperty PlaceholderTextProperty = DependencyProperty.Register(nameof(PlaceholderText), typeof(string),
            typeof(DatePicker), new PropertyMetadata(string.Empty));


        /// <summary> 
        /// Gets or sets a value indicating whether text selection is enabled. 
        /// </summary>
        public bool IsTextSelectionEnabled
        {
            get { return (bool)GetValue(IsTextSelectionEnabledProperty); }
            set { SetValue(IsTextSelectionEnabledProperty, value); }
        }
        public static readonly DependencyProperty IsTextSelectionEnabledProperty = DependencyProperty.Register(nameof(IsTextSelectionEnabled), typeof(bool),
            typeof(DatePicker), new PropertyMetadata(false));

        /// <summary> 
        /// Initializes a new instance of the <see cref="DatePicker"/> class. 
        /// </summary>
        public DatePicker()
        {
            SetValue(TemplateButtonCommandProperty, new RelayCommand<string>(OnTemplateButtonClick));
            // Thêm mới: WPF mặc định dùng en-US nên ngày hiện dạng tháng/ngày; đặt vi-VN để hiện dd/MM/yyyy.
            SetCurrentValue(LanguageProperty, XmlLanguage.GetLanguage("vi-VN"));
            SetCurrentValue(FirstDayOfWeekProperty, DayOfWeek.Monday);
            // Thêm mới: WPF ghi chuỗi ngày theo định dạng ngắn của hệ thống sau khi control tải xong hoặc đóng lịch.
            Loaded += (_, _) => QueueNormalizeDisplayText();
            CalendarClosed += (_, _) => QueueNormalizeDisplayText();
            IsKeyboardFocusWithinChanged += (_, e) =>
            {
                if (e.NewValue is bool focused && !focused)
                    QueueNormalizeDisplayText();
            };
        }

        /// <summary>Ẩn nút xóa khi chưa chọn ngày.</summary>
        private void UpdateClearButton()
        {
            // Thêm mới: Điều khiển nút xóa trong code để nút luôn hiện khi đã chọn ngày.
            var clearButton = GetTemplateChild("ClearButton") as UIElement;
            if (clearButton != null)
                clearButton.SetCurrentValue(VisibilityProperty, SelectedDate.HasValue ? Visibility.Visible : Visibility.Collapsed);
        }

        /// <summary>Định dạng lại ngày sau khi các xử lý hiện tại của WPF hoàn tất.</summary>
        private void QueueNormalizeDisplayText()
        {
            // Thêm mới: Đợi đến mức ưu tiên thấp để không bị WPF ghi đè lại.
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(NormalizeDisplayText));
        }

        /// <summary>Giữ định dạng dd/MM/yyyy khi WPF tự ghi lại chuỗi ngày ngắn.</summary>
        private void OnDateTextChanged(object sender, TextChangedEventArgs e)
        {
            // Thêm mới: Chỉ sửa chuỗi do WPF sinh ra từ ngày đang chọn; không can thiệp vào nội dung người dùng đang nhập dở.
            if (_isNormalizingText || _textBox == null || !SelectedDate.HasValue || !string.Equals(Language?.IetfLanguageTag, "vi-VN", StringComparison.OrdinalIgnoreCase))
                return;
            DateTime value = SelectedDate.Value;
            string systemText = value.ToString(SelectedDateFormat == DatePickerFormat.Long ? "D" : "d", Language.GetSpecificCulture());
            if (_textBox.Text == systemText && systemText != value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture))
                QueueNormalizeDisplayText(); // Sửa: Đợi sự kiện thay đổi hiện tại kết thúc rồi mới ghi chuỗi mới.
        }

        /// <summary>Định dạng lại ngày đã chọn thành dd/MM/yyyy để không phụ thuộc ngôn ngữ của máy.</summary>
        protected override void OnSelectedDateChanged(SelectionChangedEventArgs e)
        {
            // Thêm mới: Giữ định dạng Việt Nam sau khi lớp cơ sở cập nhật chuỗi hiển thị.
            base.OnSelectedDateChanged(e);
            NormalizeDisplayText();
            // Thêm mới: WPF có thể ghi lại chuỗi ngày sau sự kiện này, nên định dạng thêm một lần sau đó.
            QueueNormalizeDisplayText();
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            // Thêm mới: Gỡ sự kiện của template cũ trước khi theo dõi ô nhập mới.
            if (_textBox != null)
                _textBox.TextChanged -= OnDateTextChanged;
            // Sửa: Lấy DatePickerTextBox gốc của WPF.
            _textBox = GetTemplateChild(ElementTextBox) as DatePickerTextBox;
            // Thêm mới: Theo dõi để WPF không thay dd/MM/yyyy bằng d/M/yyyy.
            if (_textBox != null)
                _textBox.TextChanged += OnDateTextChanged;
            // Thêm mới: Hiển thị đúng dd/MM/yyyy cho giá trị đã gán trước khi áp template.
            NormalizeDisplayText();
            // Thêm mới: Định dạng lại sau khi template hoàn thành việc nạp dữ liệu.
            QueueNormalizeDisplayText();
        }

        /// <summary>Ghi lại chuỗi ngày đang chọn theo định dạng dd/MM/yyyy.</summary>
        private void NormalizeDisplayText()
        {
            // Sửa: WPF trả mã ngôn ngữ viết thường (vi-vn) nên so sánh không phân biệt hoa thường.
            UpdateClearButton();
            if (_isNormalizingText)
                return;
            if (string.Equals(Language?.IetfLanguageTag, "vi-VN", StringComparison.OrdinalIgnoreCase) && SelectedDate.HasValue)
            {
                // Sửa: Chỉ ghi vào DatePickerTextBox; nếu ghi DatePicker.Text, WPF sẽ phân tích lại và trả về dạng d/M/yyyy.
                // WPF tự đồng bộ chuỗi của ô nhập bên trong sang DatePicker.Text.
                if (_textBox != null && IsLoaded)
                {
                    string formatted = SelectedDate.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                    if (_textBox.Text != formatted)
                    {
                        _isNormalizingText = true;
                        try
                        {
                            _textBox.SetCurrentValue(TextBox.TextProperty, formatted);
                        }
                        finally
                        {
                            _isNormalizingText = false;
                        }
                    }
                }
            }
        }

        /// <summary> 
        /// Triggered when the user clicks the clear text button. 
        /// </summary>
        protected virtual void OnClearButtonClick()
        {
            // Sửa: Xóa trực tiếp SelectedDate để nguồn binding hai chiều nhận null, kể cả khi người dùng đã sửa chuỗi.
            if (SelectedDate.HasValue)
                SetCurrentValue(SelectedDateProperty, null);
            if (!string.IsNullOrEmpty(Text))
                SetCurrentValue(TextProperty, string.Empty);
        }

        /// <summary> 
        /// Triggered by clicking a button in the control template.
        /// </summary>
        protected virtual void OnTemplateButtonClick(string? parameter)
        {
            Debug.WriteLine($"INFO: {typeof(DatePicker)} button clicked", "Contellation.Custom.Controls.DatePicker");

            OnClearButtonClick();
        }
    }
}
