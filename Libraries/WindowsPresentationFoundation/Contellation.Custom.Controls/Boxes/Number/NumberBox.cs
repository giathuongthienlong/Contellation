using Contellation.Custom.Controls.Boxs.Number;
using Contellation.Custom.Core.Numbers;
using Contellation.Custom.Enums.Control;
using Contellation.Custom.Interfaces.Control.Number;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Ô nhập số: <see cref="Value"/> kiểu <see cref="double"/>? (hai chiều), giới hạn <see cref="Minimum"/> / <see cref="Maximum"/>,
    /// làm tròn theo <see cref="DecimalPlaces"/>, nút tăng/giảm, phím mũi tên / PageUp / PageDown và con lăn chuột.
    /// </summary>
    /// <remarks>
    /// Kế thừa <see cref="TextBox"/> nên dùng chung <c>ui:Element.Icon</c>, <c>IconPlacement</c>, <c>Placeholder</c>,
    /// <c>PlaceholderEnabled</c> và nút xóa. Hướng dẫn dùng: <c>Boxes/Number/Readme.md</c>.
    /// Chữ nhập được đọc thành <see cref="Value"/> khi nhấn Enter, bấm nút tăng/giảm hoặc mất focus
    /// (không đọc từng phím), nên binding <see cref="Value"/> chỉ cập nhật vào nguồn ở các thời điểm đó.
    /// Logic giới hạn/làm tròn/định dạng dùng chung với MAUI qua <see cref="NumberValueHelper"/>.
    /// </remarks>
    public class NumberBox : TextBox
    {
        private bool _valueUpdating;

        #region Dependency Properties

        /// <summary>Giá trị hiện tại; <see langword="null"/> khi ô trống. Binding hai chiều, cập nhật nguồn khi mất focus.</summary>
        /// <remarks>Giá trị luôn được giới hạn trong [<see cref="Minimum"/>, <see cref="Maximum"/>] (coerce).</remarks>
        public double? Value
        {
            get => (double?)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="Value"/>.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value),
            typeof(double?), typeof(NumberBox), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnValueChanged, CoerceValue, false, UpdateSourceTrigger.LostFocus));

        /// <summary>Số chữ số thập phân hiển thị và làm tròn khi người dùng nhập. Mặc định 0 (số nguyên).</summary>
        public int DecimalPlaces
        {
            get => (int)GetValue(DecimalPlacesProperty);
            set => SetValue(DecimalPlacesProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="DecimalPlaces"/>.</summary>
        public static readonly DependencyProperty DecimalPlacesProperty = DependencyProperty.Register(nameof(DecimalPlaces),
            typeof(int), typeof(NumberBox), new PropertyMetadata(0, OnFormatChanged));

        /// <summary>Bước tăng/giảm khi nhấn mũi tên, bấm nút hoặc cuộn con lăn. Mặc định 1.</summary>
        public double SmallChange
        {
            get => (double)GetValue(SmallChangeProperty);
            set => SetValue(SmallChangeProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="SmallChange"/>.</summary>
        public static readonly DependencyProperty SmallChangeProperty = DependencyProperty.Register(nameof(SmallChange), typeof(double),
            typeof(NumberBox), new PropertyMetadata(1.0d));

        /// <summary>Bước tăng/giảm lớn khi nhấn PageUp / PageDown. Mặc định 10.</summary>
        public double LargeChange
        {
            get => (double)GetValue(LargeChangeProperty);
            set => SetValue(LargeChangeProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="LargeChange"/>.</summary>
        public static readonly DependencyProperty LargeChangeProperty = DependencyProperty.Register(nameof(LargeChange), typeof(double),
            typeof(NumberBox), new PropertyMetadata(10.0d));

        /// <summary>Giá trị nhỏ nhất cho phép. Mặc định <see cref="double.MinValue"/>.</summary>
        public double Minimum
        {
            get => (double)GetValue(MinimumProperty);
            set => SetValue(MinimumProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="Minimum"/>.</summary>
        public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(nameof(Minimum), typeof(double),
            typeof(NumberBox), new PropertyMetadata(double.MinValue, OnRangeChanged));

        /// <summary>Giá trị lớn nhất cho phép. Mặc định <see cref="double.MaxValue"/>.</summary>
        public double Maximum
        {
            get => (double)GetValue(MaximumProperty);
            set => SetValue(MaximumProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="Maximum"/>.</summary>
        public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(nameof(Maximum), typeof(double),
            typeof(NumberBox), new PropertyMetadata(double.MaxValue, OnRangeChanged));

        /// <summary>Dành cho nhập biểu thức (ví dụ <c>2+3</c>). Hiện chưa được dùng, giữ lại để tương thích.</summary>
        public bool AcceptsExpression
        {
            get => (bool)GetValue(AcceptsExpressionProperty);
            set => SetValue(AcceptsExpressionProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="AcceptsExpression"/>.</summary>
        public static readonly DependencyProperty AcceptsExpressionProperty = DependencyProperty.Register(nameof(AcceptsExpression), typeof(bool),
            typeof(NumberBox), new PropertyMetadata(true));

        /// <summary>
        /// Cách hiện nút tăng/giảm: <c>Hidden</c> ẩn, <c>Inline</c> (mặc định) luôn hiện,
        /// <c>Compact</c> chỉ hiện khi rê chuột hoặc ô đang có focus.
        /// </summary>
        public NumberBoxSpinButtonPlacementMode SpinButtonPlacementMode
        {
            get => (NumberBoxSpinButtonPlacementMode)GetValue(SpinButtonPlacementModeProperty);
            set => SetValue(SpinButtonPlacementModeProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="SpinButtonPlacementMode"/>.</summary>
        public static readonly DependencyProperty SpinButtonPlacementModeProperty = DependencyProperty.Register(nameof(SpinButtonPlacementMode),
            typeof(NumberBoxSpinButtonPlacementMode), typeof(NumberBox), new PropertyMetadata(NumberBoxSpinButtonPlacementMode.Inline));

        /// <summary>
        /// Xử lý chữ không phải số: <c>InvalidInputOverwritten</c> (mặc định) khôi phục chữ theo <see cref="Value"/>;
        /// <c>Disabled</c> giữ nguyên chữ và không đổi <see cref="Value"/>.
        /// </summary>
        public NumberBoxValidationMode ValidationMode
        {
            get => (NumberBoxValidationMode)GetValue(ValidationModeProperty);
            set => SetValue(ValidationModeProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="ValidationMode"/>.</summary>
        public static readonly DependencyProperty ValidationModeProperty = DependencyProperty.Register(nameof(ValidationMode), typeof(NumberBoxValidationMode),
            typeof(NumberBox), new PropertyMetadata(NumberBoxValidationMode.InvalidInputOverwritten));

        /// <summary>Bộ định dạng tuỳ chọn. Hiện chưa được dùng để hiển thị (luôn <c>N{DecimalPlaces}</c> theo văn hoá), giữ lại để tương thích.</summary>
        public INumberFormatter? NumberFormatter
        {
            get => (INumberFormatter?)GetValue(NumberFormatterProperty);
            set => SetValue(NumberFormatterProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="NumberFormatter"/>.</summary>
        public static readonly DependencyProperty NumberFormatterProperty = DependencyProperty.Register(nameof(NumberFormatter), typeof(INumberFormatter),
            typeof(NumberBox), new PropertyMetadata(null, OnNumberFormatterChanged));

        /// <summary>
        /// Cho phép cuộn con lăn chuột để tăng/giảm <see cref="SmallChange"/> khi ô đang có focus. Mặc định <see langword="true"/>.
        /// </summary>
        public bool IsMouseWheelEnabled
        {
            get => (bool)GetValue(IsMouseWheelEnabledProperty);
            set => SetValue(IsMouseWheelEnabledProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="IsMouseWheelEnabled"/>.</summary>
        public static readonly DependencyProperty IsMouseWheelEnabledProperty = DependencyProperty.Register(nameof(IsMouseWheelEnabled), typeof(bool),
            typeof(NumberBox), new PropertyMetadata(true));

        /// <summary>
        /// Hiện nút xoá. Che (new) thuộc tính cùng tên của TextBox để NumberBox có giá trị mặc định riêng.
        /// </summary>
        public new bool ClearButtonEnabled
        {
            get => (bool)GetValue(ClearButtonEnabledProperty);
            set => SetValue(ClearButtonEnabledProperty, value);
        }

        /// <summary>Định danh thuộc tính phụ thuộc <see cref="ClearButtonEnabled"/>.</summary>
        public static new readonly DependencyProperty ClearButtonEnabledProperty =
            DependencyProperty.Register(nameof(ClearButtonEnabled), typeof(bool), typeof(NumberBox),
                new PropertyMetadata(true));
        #endregion

        /// <summary>
        /// Sự kiện này xảy ra sau khi <see cref="Value"/> thay đổi, tức sau khi người dùng nhấn Enter,
        /// bấm nút tăng/giảm, cuộn con lăn hoặc rời khỏi ô và chữ nhập được đọc thành số.
        /// </summary>
        public event RoutedEventHandler ValueChanged
        {
            add => AddHandler(ValueChangedEvent, value);
            remove => RemoveHandler(ValueChangedEvent, value);
        }

        /// <summary>Định danh sự kiện định tuyến <see cref="ValueChanged"/>.</summary>
        public static readonly RoutedEvent ValueChangedEvent = EventManager.RegisterRoutedEvent(nameof(ValueChanged),
            RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(NumberBox));

        static NumberBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(NumberBox), new FrameworkPropertyMetadata(typeof(NumberBox)));
            AcceptsReturnProperty.OverrideMetadata(typeof(NumberBox), new FrameworkPropertyMetadata(false));
            MaxLinesProperty.OverrideMetadata(typeof(NumberBox), new FrameworkPropertyMetadata(1));
            MinLinesProperty.OverrideMetadata(typeof(NumberBox), new FrameworkPropertyMetadata(1));
        }

        /// <summary>Khởi tạo ô nhập số: căn phải, bắt dán từ clipboard và hiển thị <see cref="Value"/> khi nạp.</summary>
        public NumberBox() : base()
        {

            HorizontalContentAlignment = HorizontalAlignment.Right;
            NumberFormatter ??= NumberBox.GetRegionalSettingsAwareDecimalFormatter();
            DataObject.AddPastingHandler(this, OnClipboardPaste);
            Loaded += (s, e) => UpdateTextToValue();
        }

        /// <summary> 
        /// Được gọi khi <see cref="Value"/> trong <see cref="NumberBox"/> thay đổi: cập nhật chữ hiển thị và phát <see cref="ValueChanged"/>.
        /// </summary>
        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not NumberBox numberBox) { return; }

            if (!numberBox._valueUpdating)
            {
                numberBox._valueUpdating = true;
                try { numberBox.UpdateTextToValue(); }
                finally { numberBox._valueUpdating = false; }
            }

            numberBox.RaiseEvent(new RoutedEventArgs(ValueChangedEvent, numberBox));
        }

        /// <summary>Giới hạn <see cref="Value"/> trong [Minimum, Maximum]; NaN/vô cực coi như <see langword="null"/>.</summary>
        private static object? CoerceValue(DependencyObject d, object? baseValue)
        {
            if (d is not NumberBox numberBox || baseValue is not double number) { return baseValue; }
            if (double.IsNaN(number) || double.IsInfinity(number)) { return null; }

            return (double?)NumberValueHelper.Clamp(number, numberBox.Minimum, numberBox.Maximum);
        }

        /// <summary>Khi đổi Minimum/Maximum thì chuẩn hoá lại <see cref="Value"/> hiện có.</summary>
        private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            d.CoerceValue(ValueProperty);
        }

        private static void OnFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is NumberBox nb)
                nb.UpdateTextToValue();
        }

        /// <summary>Hiển thị <see cref="Value"/> thành chữ theo <see cref="DecimalPlaces"/> và văn hoá hiện tại.</summary>
        private void UpdateTextToValue()
        {
            // SetCurrentValue để không phá binding của Text (nếu có).
            SetCurrentValue(TextProperty, NumberValueHelper.Format(Value, DecimalPlaces));
        }

        private void UpdateValueToText()
        {
            ValidateInput();
        }

        /// <summary>
        /// Đọc chữ đang nhập thành <see cref="Value"/>: làm tròn theo <see cref="DecimalPlaces"/>, giới hạn Minimum/Maximum
        /// rồi hiển thị lại chữ đã chuẩn hoá. Gọi tự động khi Enter, mất focus, bấm nút tăng/giảm.
        /// </summary>
        public void ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(Text))
            {
                SetCurrentValue(ValueProperty, null);
                PushValueToSource();
                return;
            }

            // Chữ chưa bị sửa (đang đúng định dạng của Value): giữ nguyên Value, tránh làm tròn ngầm khi chỉ rời focus.
            if (Value.HasValue && Text == NumberValueHelper.Format(Value, DecimalPlaces)) { return; }

            if (NumberValueHelper.TryParse(Text, out double result))
            {
                double? coerced = NumberValueHelper.Coerce(result, Minimum, Maximum, DecimalPlaces);
                SetCurrentValue(ValueProperty, coerced);
                UpdateTextToValue(); // Hiện lại giá trị đã làm tròn/giới hạn, kể cả khi Value không đổi.
                PushValueToSource();
            }
            else if (ValidationMode == NumberBoxValidationMode.InvalidInputOverwritten)
            {
                UpdateTextToValue(); // Khôi phục giá trị cũ
            }
        }

        // Hỗ trợ Spin Button (nếu có trong template)

        /// <summary>Tăng <see cref="SmallChange"/>.</summary>
        public void Increment() => StepValue(SmallChange);

        /// <summary>Giảm <see cref="SmallChange"/>.</summary>
        public void Decrement() => StepValue(-SmallChange);

        /// <summary>Tăng <see cref="LargeChange"/>.</summary>
        public void LargeIncrement() => StepValue(LargeChange);

        /// <summary>Giảm <see cref="LargeChange"/>.</summary>
        public void LargeDecrement() => StepValue(-LargeChange);

        private void StepValue(double? change)
        {
            System.Diagnostics.Debug.WriteLine($"INFO: {typeof(NumberBox)} {nameof(StepValue)} raised, change {change}", "Libraries.Custom.Controls.Number.NumberBox");

            /// Before adjusting the value, validate the contents of the textbox so we don't override it.
            ValidateInput();

            // Giới hạn Minimum/Maximum dùng chung với MAUI (Contellation.Custom.Core).
            var newValue = NumberValueHelper.Step(Value, change ?? 0d, Minimum, Maximum);

            SetCurrentValue(ValueProperty, newValue);
            PushValueToSource();
            MoveCaretToTextEnd();
        }

        /// <summary>
        /// Đẩy <see cref="Value"/> vào nguồn binding ngay (không đợi mất focus) khi người dùng xác nhận bằng Enter,
        /// nút tăng/giảm, con lăn hoặc nút xóa. Bỏ qua nếu không có binding hoặc binding chỉ một chiều xuống.
        /// </summary>
        private void PushValueToSource()
        {
            BindingExpression? expression = GetBindingExpression(ValueProperty);
            if (expression is null || expression.ParentBinding.Mode is BindingMode.OneWay or BindingMode.OneTime) { return; }

            expression.UpdateSource();
        }

        /// <inheritdoc />
        /// <remarks>
        /// Xử lý ở Preview để ô nhập không di chuyển con trỏ khi nhấn mũi tên, và giữ phím thì tăng/giảm liên tục.
        /// </remarks>
        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);

            if (e.Handled || IsReadOnly || !IsEnabled) { return; }

            switch (e.Key)
            {
                case Key.PageUp:
                    LargeIncrement();
                    e.Handled = true;
                    break;
                case Key.PageDown:
                    LargeDecrement();
                    e.Handled = true;
                    break;
                case Key.Up:
                    Increment();
                    e.Handled = true;
                    break;
                case Key.Down:
                    Decrement();
                    e.Handled = true;
                    break;
            }
        }

        /// <inheritdoc />
        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);

            if (IsReadOnly) { return; }

            if (e.Key == Key.Enter && TextWrapping != TextWrapping.Wrap)
            {
                ValidateInput();
                MoveCaretToTextEnd();
            }
        }

        /// <inheritdoc />
        /// <remarks>Chỉ tăng/giảm khi ô đang có focus và <see cref="IsMouseWheelEnabled"/>, để không chặn cuộn của trang.</remarks>
        protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
        {
            base.OnPreviewMouseWheel(e);

            if (e.Handled || !IsMouseWheelEnabled || IsReadOnly || !IsEnabled || !IsKeyboardFocusWithin || e.Delta == 0) { return; }

            if (e.Delta > 0) { Increment(); } else { Decrement(); }
            e.Handled = true;
        }

        /// <inheritdoc />
        /// <remarks>Xoá chữ thì cũng đặt <see cref="Value"/> về <see langword="null"/>.</remarks>
        protected override void OnClearButtonClick()
        {
            base.OnClearButtonClick();
            SetCurrentValue(ValueProperty, null);
            PushValueToSource();
        }

        /// <inheritdoc />
        protected override void OnTemplateButtonClick(string? parameter)
        {
            System.Diagnostics.Debug.WriteLine($"INFO: {typeof(NumberBox)} button clicked with param: {parameter}", "Libraries.Custom.Controls.Number.NumberBox");

            switch (parameter)
            {
                case "clear":
                    OnClearButtonClick();

                    break;
                case "increment":
                    Increment();
                    //StepValue(SmallChange);

                    break;
                case "decrement":
                    Decrement();
                    //StepValue(-SmallChange);

                    break;
            }

            /// NOTE: Focus looks and works well with mouse and Clear button. But it sucks for spin buttons
            _ = Focus();
        }

        /// <inheritdoc />
        protected override void OnLostFocus(RoutedEventArgs e)
        {
            base.OnLostFocus(e);
            UpdateValueToText();// ValidateInput();
        }

        /// <inheritdoc />
        /// <remarks>
        /// Chỉ cho gõ chữ số; dấu <c>.</c> hoặc <c>,</c> được đổi thành dấu thập phân của văn hoá hiện tại và chỉ nhận khi
        /// <see cref="DecimalPlaces"/> &gt; 0 (một dấu); dấu <c>-</c> chỉ nhận ở đầu và khi <see cref="Minimum"/> &lt; 0.
        /// </remarks>
        protected override void OnPreviewTextInput(TextCompositionEventArgs e)
        {
            if (IsReadOnly || string.IsNullOrEmpty(e.Text))
            {
                base.OnPreviewTextInput(e);
                return;
            }

            string remaining = Text.Remove(SelectionStart, SelectionLength);

            foreach (char c in e.Text)
            {
                if (c is >= '0' and <= '9') { continue; }

                if (c is '.' or ',')
                {
                    e.Handled = true;

                    string separator = CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator;
                    if (e.Text.Length == 1 && DecimalPlaces > 0 && !remaining.Contains(separator))
                    {
                        // Chèn đúng dấu thập phân của văn hoá (ví dụ vi-VN là dấu phẩy).
                        int start = SelectionStart;
                        SetCurrentValue(TextProperty, remaining.Insert(start, separator));
                        CaretIndex = start + separator.Length;
                    }

                    return;
                }

                if (c == '-' && e.Text.Length == 1 && Minimum < 0 && SelectionStart == 0 && !remaining.Contains('-')) { continue; }

                e.Handled = true;
                return;
            }

            base.OnPreviewTextInput(e);
        }


        /// <inheritdoc />
        protected override void OnTemplateChanged(System.Windows.Controls.ControlTemplate oldTemplate, System.Windows.Controls.ControlTemplate newTemplate)
        {
            base.OnTemplateChanged(oldTemplate, newTemplate);

            /// If Text has been set, but Value hasn't, update Value based on Text.
            if (Value.HasValue) { UpdateTextToValue(); }
            else if (!string.IsNullOrWhiteSpace(Text)) { ValidateInput(); }
        }

        /// <summary> 
        /// Được gọi khi dán vào <see cref="NumberBox"/>: hủy lệnh dán nếu nội dung clipboard không phải số.
        /// </summary>
        protected virtual void OnClipboardPaste(object sender, DataObjectPastingEventArgs e)
        {
            if (sender is not NumberBox) { return; }

            if (e.DataObject.GetDataPresent(DataFormats.UnicodeText)
                && e.DataObject.GetData(DataFormats.UnicodeText) is string pasted
                && NumberValueHelper.TryParse(pasted.Trim(), out _))
            {
                return;
            }

            e.CancelCommand();
        }

        private void MoveCaretToTextEnd()
        {
            CaretIndex = Text.Length;
        }

        private static INumberFormatter GetRegionalSettingsAwareDecimalFormatter() { return new ValidateNumberFormatter(); }

        private static void OnNumberFormatterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is not INumberParser) { throw new InvalidOperationException($"{nameof(NumberFormatter)} must implement {typeof(INumberParser)}"); }
        }
    }
}
