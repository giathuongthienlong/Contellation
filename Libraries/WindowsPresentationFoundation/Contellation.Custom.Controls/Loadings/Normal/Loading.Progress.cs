using Contellation.Custom.Enums;
using System.Globalization;

namespace Contellation.Custom.Controls
{
    // Thêm mới (yêu cầu: "Loadings thêm chức năng load phần trăm dựa theo số lượng hoặc dung lượng").
    // Thiết kế giữ nguyên cách dùng cũ: IsIndeterminate = true (mặc định) → hoạt ảnh như trước theo Mode.
    // IsIndeterminate = false → style mặc định (DefaultLoadingBaseStyle, nên mọi DefaultLoading{Mode}Style và style BasedOn chúng)
    // tự đổi sang template có tiến độ (vòng hoặc thanh theo ProgressShape) và hiện chữ tiến độ.
    // Mọi giá trị tính toán (Percentage, Progress, ...Text) là DP chỉ đọc → template riêng của người dùng bind thẳng được.
    public partial class Loading
    {
        /// <summary>true (mặc định) = hoạt ảnh chờ không xác định; false = hiện tiến độ theo <see cref="Value"/>/<see cref="Maximum"/>.</summary>
        public bool IsIndeterminate
        {
            get { return (bool)GetValue(IsIndeterminateProperty); }
            set { SetValue(IsIndeterminateProperty, value); }
        }
        public static readonly DependencyProperty IsIndeterminateProperty = DependencyProperty.Register(nameof(IsIndeterminate), typeof(bool),
            typeof(Loading), new PropertyMetadata(true));

        /// <summary>Giá trị đã xong: số mục đã xử lý, số byte đã tải hoặc phần trăm (tuỳ <see cref="ProgressUnit"/>).</summary>
        public double Value
        {
            get { return (double)GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(double),
            typeof(Loading), new PropertyMetadata(0d, OnProgressInputChanged), IsValidProgressNumber);

        /// <summary>Tổng: tổng số mục, tổng số byte hoặc 100 (mặc định, dùng cho phần trăm).</summary>
        public double Maximum
        {
            get { return (double)GetValue(MaximumProperty); }
            set { SetValue(MaximumProperty, value); }
        }
        public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(nameof(Maximum), typeof(double),
            typeof(Loading), new PropertyMetadata(100d, OnProgressInputChanged), IsValidProgressNumber);

        // Chặn NaN/vô hạn: phép chia Value/Maximum sẽ ra NaN và vòng tiến độ vẽ sai. Giá trị âm được kẹp về 0 khi tính.
        private static bool IsValidProgressNumber(object value) => value is double d && !double.IsNaN(d) && !double.IsInfinity(d);

        /// <summary>Đơn vị của Value/Maximum: Percent (mặc định), Count (số lượng), Bytes (dung lượng).</summary>
        public LoadingProgressUnit ProgressUnit
        {
            get { return (LoadingProgressUnit)GetValue(ProgressUnitProperty); }
            set { SetValue(ProgressUnitProperty, value); }
        }
        public static readonly DependencyProperty ProgressUnitProperty = DependencyProperty.Register(nameof(ProgressUnit), typeof(LoadingProgressUnit),
            typeof(Loading), new PropertyMetadata(LoadingProgressUnit.Percent, OnProgressInputChanged));

        /// <summary>Hình chỉ báo tiến độ của style mặc định: Ring (mặc định) hoặc Bar.</summary>
        public LoadingProgressShape ProgressShape
        {
            get { return (LoadingProgressShape)GetValue(ProgressShapeProperty); }
            set { SetValue(ProgressShapeProperty, value); }
        }
        public static readonly DependencyProperty ProgressShapeProperty = DependencyProperty.Register(nameof(ProgressShape), typeof(LoadingProgressShape),
            typeof(Loading), new PropertyMetadata(LoadingProgressShape.Ring));

        /// <summary>
        /// Chuỗi định dạng chữ tiến độ (null = mặc định theo đơn vị). Tham số: {0} = phần trăm (số 0..100), {1} = Value đã định dạng,
        /// {2} = Maximum đã định dạng, {3} = phần trăm dạng chữ ("42%"). Ví dụ: "Đã tải {1} / {2}" hoặc "{0:0.0} %".
        /// </summary>
        public string? ProgressTextFormat
        {
            get { return (string?)GetValue(ProgressTextFormatProperty); }
            set { SetValue(ProgressTextFormatProperty, value); }
        }
        public static readonly DependencyProperty ProgressTextFormatProperty = DependencyProperty.Register(nameof(ProgressTextFormat), typeof(string),
            typeof(Loading), new PropertyMetadata(null, OnProgressInputChanged));

        /// <summary>Hiện chữ tiến độ trong template mặc định (mặc định true).</summary>
        public bool ShowProgressText
        {
            get { return (bool)GetValue(ShowProgressTextProperty); }
            set { SetValue(ShowProgressTextProperty, value); }
        }
        public static readonly DependencyProperty ShowProgressTextProperty = DependencyProperty.Register(nameof(ShowProgressText), typeof(bool),
            typeof(Loading), new PropertyMetadata(true));

        /// <summary>Độ dày nét vòng / chiều cao thanh tiến độ (px), mặc định 4.</summary>
        public double ProgressThickness
        {
            get { return (double)GetValue(ProgressThicknessProperty); }
            set { SetValue(ProgressThicknessProperty, value); }
        }
        public static readonly DependencyProperty ProgressThicknessProperty = DependencyProperty.Register(nameof(ProgressThickness), typeof(double),
            typeof(Loading), new PropertyMetadata(4d));

        // ---------------- Giá trị chỉ đọc (tính từ Value/Maximum/ProgressUnit) ----------------

        private static readonly DependencyPropertyKey PercentagePropertyKey = DependencyProperty.RegisterReadOnly(nameof(Percentage), typeof(double),
            typeof(Loading), new PropertyMetadata(0d));
        public static readonly DependencyProperty PercentageProperty = PercentagePropertyKey.DependencyProperty;
        /// <summary>Phần trăm đã xong (0..100), chỉ đọc.</summary>
        public double Percentage => (double)GetValue(PercentageProperty);

        private static readonly DependencyPropertyKey ProgressPropertyKey = DependencyProperty.RegisterReadOnly(nameof(Progress), typeof(double),
            typeof(Loading), new PropertyMetadata(0d));
        public static readonly DependencyProperty ProgressProperty = ProgressPropertyKey.DependencyProperty;
        /// <summary>Tỉ lệ đã xong (0..1), chỉ đọc – tiện bind vào <see cref="LoadingProgressVisual.Progress"/> hoặc ScaleTransform.</summary>
        public double Progress => (double)GetValue(ProgressProperty);

        private static readonly DependencyPropertyKey PercentageTextPropertyKey = DependencyProperty.RegisterReadOnly(nameof(PercentageText), typeof(string),
            typeof(Loading), new PropertyMetadata("0%"));
        public static readonly DependencyProperty PercentageTextProperty = PercentageTextPropertyKey.DependencyProperty;
        /// <summary>Phần trăm dạng chữ, ví dụ "42%" (chỉ đọc).</summary>
        public string PercentageText => (string)GetValue(PercentageTextProperty);

        private static readonly DependencyPropertyKey DetailTextPropertyKey = DependencyProperty.RegisterReadOnly(nameof(DetailText), typeof(string),
            typeof(Loading), new PropertyMetadata(string.Empty));
        public static readonly DependencyProperty DetailTextProperty = DetailTextPropertyKey.DependencyProperty;
        /// <summary>
        /// Chữ phụ (chỉ đọc) – template vòng hiện dưới vòng: có <see cref="ProgressTextFormat"/> → bằng <see cref="ProgressText"/>;
        /// không có → "đã xong / tổng" theo đơn vị (ví dụ "42 / 100", "12.3 MB / 50 MB"); rỗng khi đơn vị là Percent.
        /// </summary>
        public string DetailText => (string)GetValue(DetailTextProperty);

        private static readonly DependencyPropertyKey ProgressTextPropertyKey = DependencyProperty.RegisterReadOnly(nameof(ProgressText), typeof(string),
            typeof(Loading), new PropertyMetadata("0%"));
        public static readonly DependencyProperty ProgressTextProperty = ProgressTextPropertyKey.DependencyProperty;
        /// <summary>Chữ tiến độ đầy đủ theo <see cref="ProgressTextFormat"/> hoặc mặc định theo đơn vị (chỉ đọc).</summary>
        public string ProgressText => (string)GetValue(ProgressTextProperty);

        private static void OnProgressInputChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((Loading)d).UpdateProgressValues();

        // Tính lại mọi giá trị chỉ đọc một lần mỗi khi đầu vào đổi (không dùng MultiBinding/converter trong template → nhẹ hơn và
        // template tuỳ biến chỉ cần bind vào kết quả).
        private void UpdateProgressValues()
        {
            double max = Math.Max(0, Maximum);
            double value = Math.Max(0, Value);
            double ratio = max > 0 ? Math.Min(1, value / max) : 0;
            double percent = ratio * 100;
            var culture = CultureInfo.CurrentCulture;

            string percentText = FormatPercent(percent, culture);
            string detailBase = ProgressUnit switch
            {
                LoadingProgressUnit.Count => $"{FormatCount(value, culture)} / {FormatCount(max, culture)}",
                LoadingProgressUnit.Bytes => $"{FormatBytes(value, culture)} / {FormatBytes(max, culture)}",
                _ => string.Empty,
            };

            string progressText;
            if (!string.IsNullOrEmpty(ProgressTextFormat))
            {
                string vText = ProgressUnit == LoadingProgressUnit.Bytes ? FormatBytes(value, culture) : FormatCount(value, culture);
                string mText = ProgressUnit == LoadingProgressUnit.Bytes ? FormatBytes(max, culture) : FormatCount(max, culture);
                try { progressText = string.Format(culture, ProgressTextFormat!, percent, vText, mText, percentText); }
                // Chuỗi định dạng sai (ví dụ "{5}") không được làm sập giao diện → quay về chữ mặc định.
                catch (FormatException) { progressText = DefaultProgressText(percentText, detailBase); }
            }
            else
            {
                progressText = DefaultProgressText(percentText, detailBase);
            }
            // Chữ phụ: người dùng đặt định dạng riêng → hiện đúng chữ của họ dưới vòng; không thì "đã xong / tổng" (phần trăm đã ở giữa vòng).
            string detailText = string.IsNullOrEmpty(ProgressTextFormat) ? detailBase : progressText;

            SetValue(ProgressPropertyKey, ratio);
            SetValue(PercentagePropertyKey, percent);
            SetValue(PercentageTextPropertyKey, percentText);
            SetValue(DetailTextPropertyKey, detailText);
            SetValue(ProgressTextPropertyKey, progressText);
        }

        private static string DefaultProgressText(string percentText, string valueText)
            => string.IsNullOrEmpty(valueText) ? percentText : $"{valueText} ({percentText})";

        // Làm tròn xuống số nguyên để không hiện "100%" khi mới 99.6% (người dùng tưởng đã xong).
        private static string FormatPercent(double percent, CultureInfo culture)
            => Math.Floor(percent).ToString("0", culture) + "%";

        /// <summary>Định dạng số lượng có phân cách hàng nghìn, ví dụ 12,345 (theo culture hiện tại).</summary>
        public static string FormatCount(double count, CultureInfo? culture = null)
            => Math.Round(count).ToString("N0", culture ?? CultureInfo.CurrentCulture);

        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): ByteUnits → _byteUnits. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private static readonly string[] _byteUnits = { "B", "KB", "MB", "GB", "TB", "PB" };

        /// <summary>Đổi số byte sang chuỗi dễ đọc (cơ số 1024), ví dụ 12.3 MB. Dùng được cả ngoài control (ViewModel, converter...).</summary>
        public static string FormatBytes(double bytes, CultureInfo? culture = null)
        {
            culture ??= CultureInfo.CurrentCulture;
            int unit = 0;
            double size = Math.Max(0, bytes);
            while (size >= 1024 && unit < _byteUnits.Length - 1) { size /= 1024; unit++; }
            // Byte lẻ hiện số nguyên; đơn vị lớn hơn hiện 1 chữ số thập phân (bỏ ".0").
            return (unit == 0 ? Math.Round(size).ToString("0", culture) : size.ToString("0.#", culture)) + " " + _byteUnits[unit];
        }

        /// <summary>
        /// Tạo <see cref="IProgress{T}"/> báo Value từ luồng nền (Progress&lt;T&gt; tự chuyển về luồng UI nơi gọi hàm này).
        /// Ví dụ: <c>var p = loading.CreateProgress(); await Task.Run(() =&gt; Work(p));</c>.
        /// </summary>
        // Thêm tiện ích: code-behind không MVVM vẫn báo tiến độ dễ dàng mà không phải tự Dispatcher.Invoke.
        public IProgress<double> CreateProgress() => new Progress<double>(v => SetCurrentValue(ValueProperty, v));
    }
}
