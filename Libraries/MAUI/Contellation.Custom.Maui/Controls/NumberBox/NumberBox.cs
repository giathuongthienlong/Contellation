using Contellation.Custom.Core.Numbers;
using Contellation.Custom.Enums.Control;
using Contellation.Custom.Interfaces.Control.Number;

namespace Contellation.Custom.Maui.Controls
{
    /// <summary>
    /// Ô nhập số Contellation cho MAUI (tương đương ui:NumberBox của WPF): <see cref="Value"/> hai chiều,
    /// <see cref="Minimum"/>/<see cref="Maximum"/>, <see cref="DecimalPlaces"/>, nút tăng/giảm.
    /// </summary>
    /// <remarks>
    /// Làm tròn/giới hạn/định dạng dùng <see cref="NumberValueHelper"/> trong Contellation.Custom.Core (chung với WPF).
    /// Giá trị được kiểm tra khi nhấn Enter/Done hoặc khi mất focus (giống UpdateSourceTrigger=LostFocus của WPF).
    /// </remarks>
    public class NumberBox : TextBox
    {
        /// <summary>Định danh thuộc tính <see cref="Value"/> (mặc định hai chiều, tự làm tròn và giới hạn).</summary>
        public static readonly BindableProperty ValueProperty = BindableProperty.Create(
            nameof(Value), typeof(double?), typeof(NumberBox), null, BindingMode.TwoWay,
            coerceValue: (_bindable, _value) => ((NumberBox)_bindable).CoerceNumber((double?)_value),
            propertyChanged: (_bindable, _oldValue, _newValue) => ((NumberBox)_bindable).OnValuePropertyChanged((double?)_oldValue, (double?)_newValue));

        /// <summary>Định danh thuộc tính <see cref="Minimum"/>.</summary>
        public static readonly BindableProperty MinimumProperty = BindableProperty.Create(
            nameof(Minimum), typeof(double), typeof(NumberBox), double.MinValue,
            propertyChanged: (_bindable, _oldValue, _newValue) => ((NumberBox)_bindable).OnRangeOrFormatChanged());

        /// <summary>Định danh thuộc tính <see cref="Maximum"/>.</summary>
        public static readonly BindableProperty MaximumProperty = BindableProperty.Create(
            nameof(Maximum), typeof(double), typeof(NumberBox), double.MaxValue,
            propertyChanged: (_bindable, _oldValue, _newValue) => ((NumberBox)_bindable).OnRangeOrFormatChanged());

        /// <summary>Định danh thuộc tính <see cref="DecimalPlaces"/>.</summary>
        public static readonly BindableProperty DecimalPlacesProperty = BindableProperty.Create(
            nameof(DecimalPlaces), typeof(int), typeof(NumberBox), 0,
            propertyChanged: (_bindable, _oldValue, _newValue) => ((NumberBox)_bindable).OnRangeOrFormatChanged());

        /// <summary>Định danh thuộc tính <see cref="SmallChange"/>.</summary>
        public static readonly BindableProperty SmallChangeProperty = BindableProperty.Create(
            nameof(SmallChange), typeof(double), typeof(NumberBox), 1d);

        /// <summary>Định danh thuộc tính <see cref="LargeChange"/>.</summary>
        public static readonly BindableProperty LargeChangeProperty = BindableProperty.Create(
            nameof(LargeChange), typeof(double), typeof(NumberBox), 10d);

        /// <summary>Định danh thuộc tính <see cref="SpinButtonPlacementMode"/>.</summary>
        public static readonly BindableProperty SpinButtonPlacementModeProperty = BindableProperty.Create(
            nameof(SpinButtonPlacementMode), typeof(NumberBoxSpinButtonPlacementMode), typeof(NumberBox), NumberBoxSpinButtonPlacementMode.Inline,
            propertyChanged: (_bindable, _oldValue, _newValue) => ((NumberBox)_bindable).UpdateButtons());

        /// <summary>Định danh thuộc tính <see cref="ValidationMode"/>.</summary>
        public static readonly BindableProperty ValidationModeProperty = BindableProperty.Create(
            nameof(ValidationMode), typeof(NumberBoxValidationMode), typeof(NumberBox), NumberBoxValidationMode.InvalidInputOverwritten);

        /// <summary>Định danh thuộc tính <see cref="NumberFormatter"/>.</summary>
        public static readonly BindableProperty NumberFormatterProperty = BindableProperty.Create(
            nameof(NumberFormatter), typeof(INumberFormatter), typeof(NumberBox), null,
            propertyChanged: (_bindable, _oldValue, _newValue) => ((NumberBox)_bindable).UpdateTextFromValue());

        private readonly Microsoft.Maui.Controls.Button _decrementButton;
        private readonly Microsoft.Maui.Controls.Button _incrementButton;
        private readonly VerticalStackLayout _compactSpin;
        private bool _updatingText;

        /// <summary>
        /// Tạo ô nhập số (bàn phím số, nút xoá, nút −/+).
        /// </summary>
        public NumberBox()
        {
            Keyboard = Keyboard.Numeric;
            InnerEntry.HorizontalTextAlignment = TextAlignment.End;

            _decrementButton = CreateIconButton("−", "Giảm");
            _decrementButton.Clicked += (_sender, _e) => Decrement();
            _incrementButton = CreateIconButton("+", "Tăng");
            _incrementButton.Clicked += (_sender, _e) => Increment();
            TrailingButtons.Children.Add(_decrementButton);
            TrailingButtons.Children.Add(_incrementButton);

            // Kiểu Compact: hai nút nhỏ ▲/▼ xếp dọc, chiếm ít chỗ hơn cặp −/+ nằm ngang.
            Microsoft.Maui.Controls.Button up = CreateCompactSpinButton("▲", "Tăng");
            up.Clicked += (_sender, _e) => Increment();
            Microsoft.Maui.Controls.Button down = CreateCompactSpinButton("▼", "Giảm");
            down.Clicked += (_sender, _e) => Decrement();
            _compactSpin = new VerticalStackLayout { Spacing = 0, VerticalOptions = LayoutOptions.Center };
            _compactSpin.Children.Add(up);
            _compactSpin.Children.Add(down);
            TrailingButtons.Children.Add(_compactSpin);

            UpdateButtons();
        }

        /// <summary>Xảy ra khi <see cref="Value"/> thay đổi (sau khi làm tròn và giới hạn).</summary>
        public event EventHandler<NumberBoxValueChangedEventArgs>? ValueChanged;

        /// <summary>Giá trị số; <c>null</c> khi ô trống. Mặc định hai chiều.
        /// Chữ người dùng gõ chỉ được đọc vào Value khi nhấn Enter/Done hoặc mất focus.</summary>
        public double? Value
        {
            get => (double?)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        /// <summary>Giá trị nhỏ nhất (mặc định <see cref="double.MinValue"/>).</summary>
        public double Minimum
        {
            get => (double)GetValue(MinimumProperty);
            set => SetValue(MinimumProperty, value);
        }

        /// <summary>Giá trị lớn nhất (mặc định <see cref="double.MaxValue"/>).</summary>
        public double Maximum
        {
            get => (double)GetValue(MaximumProperty);
            set => SetValue(MaximumProperty, value);
        }

        /// <summary>Số chữ số thập phân hiển thị và làm tròn (0..15, mặc định 0).</summary>
        public int DecimalPlaces
        {
            get => (int)GetValue(DecimalPlacesProperty);
            set => SetValue(DecimalPlacesProperty, value);
        }

        /// <summary>Bước tăng/giảm của nút −/+ (mặc định 1).</summary>
        public double SmallChange
        {
            get => (double)GetValue(SmallChangeProperty);
            set => SetValue(SmallChangeProperty, value);
        }

        /// <summary>Bước tăng/giảm lớn cho <see cref="LargeIncrement"/>/<see cref="LargeDecrement"/> (mặc định 10).</summary>
        public double LargeChange
        {
            get => (double)GetValue(LargeChangeProperty);
            set => SetValue(LargeChangeProperty, value);
        }

        /// <summary>
        /// Cách hiện nút tăng/giảm: <see cref="NumberBoxSpinButtonPlacementMode.Hidden"/> ẩn;
        /// <see cref="NumberBoxSpinButtonPlacementMode.Inline"/> (mặc định) hiện cặp −/+ nằm ngang;
        /// <see cref="NumberBoxSpinButtonPlacementMode.Compact"/> hiện cặp ▲/▼ nhỏ xếp dọc
        /// (MAUI chưa tự mở rộng theo focus như WPF).
        /// </summary>
        public NumberBoxSpinButtonPlacementMode SpinButtonPlacementMode
        {
            get => (NumberBoxSpinButtonPlacementMode)GetValue(SpinButtonPlacementModeProperty);
            set => SetValue(SpinButtonPlacementModeProperty, value);
        }

        /// <summary>
        /// Xử lý đầu vào không hợp lệ: <see cref="NumberBoxValidationMode.InvalidInputOverwritten"/> (mặc định) khôi phục chữ
        /// theo <see cref="Value"/>; <see cref="NumberBoxValidationMode.Disabled"/> giữ nguyên chữ và không đổi <see cref="Value"/>.
        /// </summary>
        public NumberBoxValidationMode ValidationMode
        {
            get => (NumberBoxValidationMode)GetValue(ValidationModeProperty);
            set => SetValue(ValidationModeProperty, value);
        }

        /// <summary>
        /// Bộ định dạng tuỳ chọn (ví dụ <c>ValidateNumberFormatter</c> của Core). <c>null</c> (mặc định) → định dạng
        /// <c>N{DecimalPlaces}</c> theo văn hoá hiện tại. Nếu đối tượng cũng là <see cref="INumberParser"/> thì dùng để đọc số.
        /// </summary>
        public INumberFormatter? NumberFormatter
        {
            get => (INumberFormatter?)GetValue(NumberFormatterProperty);
            set => SetValue(NumberFormatterProperty, value);
        }

        /// <summary>Tăng <see cref="SmallChange"/>.</summary>
        public void Increment() => StepValue(SmallChange);

        /// <summary>Giảm <see cref="SmallChange"/>.</summary>
        public void Decrement() => StepValue(-SmallChange);

        /// <summary>Tăng <see cref="LargeChange"/>.</summary>
        public void LargeIncrement() => StepValue(LargeChange);

        /// <summary>Giảm <see cref="LargeChange"/>.</summary>
        public void LargeDecrement() => StepValue(-LargeChange);

        /// <summary>
        /// Đọc chữ đang nhập thành <see cref="Value"/> (gọi tự động khi Enter/Done hoặc mất focus).
        /// </summary>
        public void ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(Text))
            {
                Value = null;
                return;
            }

            if (TryParse(Text, out double result))
            {
                Value = result;
                UpdateTextFromValue();
            }
            else if (ValidationMode == NumberBoxValidationMode.InvalidInputOverwritten)
            {
                UpdateTextFromValue();
            }
        }

        /// <inheritdoc />
        protected override void OnCompleted()
        {
            ValidateInput();
            base.OnCompleted();
        }

        /// <inheritdoc />
        protected override void OnEntryUnfocused()
        {
            ValidateInput();
        }

        /// <inheritdoc />
        protected override void OnClearButtonClick()
        {
            Value = null;
            base.OnClearButtonClick();
        }

        /// <inheritdoc />
        protected override void UpdateButtons()
        {
            base.UpdateButtons();

            if (_incrementButton is null || _decrementButton is null || _compactSpin is null) { return; }

            bool canSpin = IsEnabled && !IsReadOnly;
            bool showInline = canSpin && SpinButtonPlacementMode == NumberBoxSpinButtonPlacementMode.Inline;
            bool showCompact = canSpin && SpinButtonPlacementMode == NumberBoxSpinButtonPlacementMode.Compact;
            _incrementButton.IsVisible = showInline;
            _decrementButton.IsVisible = showInline;
            _compactSpin.IsVisible = showCompact;
        }

        private static Microsoft.Maui.Controls.Button CreateCompactSpinButton(string _glyph, string _description)
        {
            Microsoft.Maui.Controls.Button button = CreateIconButton(_glyph, _description);
            button.FontSize = 8;
            button.Padding = new Thickness(0);
            button.MinimumWidthRequest = 24;
            button.MinimumHeightRequest = 16;
            button.WidthRequest = 24;
            button.HeightRequest = 16;
            return button;
        }

        private void StepValue(double _change)
        {
            ValidateInput();
            Value = NumberValueHelper.Step(Value, _change, Minimum, Maximum);
        }

        private double? CoerceNumber(double? _value)
        {
            return NumberValueHelper.Coerce(_value, Minimum, Maximum, DecimalPlaces);
        }

        private void OnValuePropertyChanged(double? _oldValue, double? _newValue)
        {
            UpdateTextFromValue();
            ValueChanged?.Invoke(this, new NumberBoxValueChangedEventArgs(_oldValue, _newValue));
        }

        private void OnRangeOrFormatChanged()
        {
            // Áp lại làm tròn/giới hạn cho giá trị hiện tại.
            double? coerced = CoerceNumber(Value);
            if (coerced != Value)
            {
                Value = coerced;
            }
            else
            {
                UpdateTextFromValue();
            }
        }

        private void UpdateTextFromValue()
        {
            if (_updatingText) { return; }

            _updatingText = true;
            Text = NumberFormatter is INumberFormatter formatter && Value is double value
                ? formatter.FormatDouble(value)
                : NumberValueHelper.Format(Value, DecimalPlaces);
            _updatingText = false;
        }

        private bool TryParse(string _text, out double _value)
        {
            if (NumberFormatter is INumberParser parser)
            {
                double? parsed = parser.ParseDouble(_text);
                _value = parsed ?? 0d;
                return parsed.HasValue;
            }

            return NumberValueHelper.TryParse(_text, out _value);
        }
    }
}
