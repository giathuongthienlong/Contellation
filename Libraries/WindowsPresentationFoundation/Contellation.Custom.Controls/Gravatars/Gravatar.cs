using Contellation.Custom.Controls.Gravatars;
using Contellation.Custom.Enums.Control;
using Contellation.Custom.Interfaces.Control;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;

namespace Contellation.Custom.Controls
{
    // Viết lại (yêu cầu "Gravatars điều chỉnh cho thuận tiện, dễ dùng hơn"):
    //  - Trước: chỉ có Id (→ identicon) và Source (→ đè Background). Muốn hình tròn phải đổi Style, không có ảnh Gravatar thật,
    //    không có chữ viết tắt, Background người dùng bị ghi đè khi đặt Source.
    //  - Nay: chỉ cần <ui:Gravatar Email="a@b.com" Size="40" Shape="Circle"/>.
    //    Thứ tự hiển thị: Source (ảnh tự cung cấp) > ảnh gravatar.com theo Email (tải nền, có đệm) > Fallback (Identicon / Initials / None).
    //    Trong lúc tải hoặc khi email không có Gravatar/mất mạng → hiện Fallback, UI không bị chặn.
    //  - Giữ tương thích: Id, Source, Generator, các khoá style GravatarBaseStyle/GravatarCircle/GravatarCircleImg vẫn dùng được.
    /// <summary>Ảnh đại diện: ảnh riêng, ảnh Gravatar theo email, identicon hoặc chữ viết tắt.</summary>
    public class Gravatar : ContentControl
    {
        // Thêm: thiếu DefaultStyleKey → control dùng style của ContentControl, template Gravatar.xaml không được áp dụng.
        static Gravatar()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Gravatar), new FrameworkPropertyMetadata(typeof(Gravatar)));
        }

        // Một generator dùng chung làm giá trị mặc định (GravatarGenerator không có trạng thái) – như trước.
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): DefaultGenerator → _defaultGenerator. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private static readonly In_Gravatar _defaultGenerator = new GravatarGenerator();

        // Nội dung identicon do control tự sinh: chỉ thay/xoá Content khi Content đang là thứ control tự đặt,
        // để Content người dùng tự đặt không bị ghi đè (trước đây đổi Id là ghi đè Content).
        private object? _generatedContent;
        // Tăng mỗi lần làm mới: kết quả tải ảnh về muộn của email cũ sẽ bị bỏ qua (tránh hiện nhầm ảnh khi Email đổi nhanh, ví dụ cuộn danh sách).
        private int _loadVersion;

        public Gravatar()
        {
            // Kích thước thật chỉ biết sau layout: cập nhật bán kính tròn và cỡ chữ viết tắt theo kích thước.
            SizeChanged += (_, _) => UpdateSizeDependentValues();
        }

        // ================================ Thuộc tính cũ (giữ tương thích) ================================

        /// <summary>Bộ sinh identicon (mặc định <see cref="GravatarGenerator"/>). Có thể thay bằng bộ sinh riêng.</summary>
        public In_Gravatar Generator
        {
            get { return (In_Gravatar)GetValue(GeneratorProperty); }
            set { SetValue(GeneratorProperty, value); }
        }
        // Sửa: thêm callback – trước đây đổi Generator không vẽ lại.
        public static readonly DependencyProperty GeneratorProperty = DependencyProperty.Register(nameof(Generator), typeof(In_Gravatar),
            typeof(Gravatar), new PropertyMetadata(_defaultGenerator, OnAnyChanged));

        /// <summary>Chuỗi bất kỳ để sinh identicon (tên đăng nhập, mã người dùng...). Không có thì dùng Email.</summary>
        public string? Id
        {
            get { return (string?)GetValue(IdProperty); }
            set { SetValue(IdProperty, value); }
        }
        public static readonly DependencyProperty IdProperty = DependencyProperty.Register(nameof(Id), typeof(string),
            typeof(Gravatar), new PropertyMetadata(default(string), OnAnyChanged));

        /// <summary>Ảnh tự cung cấp – ưu tiên cao nhất.</summary>
        public ImageSource? Source
        {
            get { return (ImageSource?)GetValue(SourceProperty); }
            set { SetValue(SourceProperty, value); }
        }
        // Sửa: trước đây Source ghi đè Background của người dùng bằng ImageBrush; nay ảnh vẽ ở lớp riêng (ActualImageBrush), Background giữ nguyên.
        public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(nameof(Source), typeof(ImageSource),
            typeof(Gravatar), new PropertyMetadata(default(ImageSource), OnAnyChanged));

        // ================================ Thuộc tính mới ================================

        /// <summary>Email: tải ảnh từ gravatar.com (băm SHA-256, chỉ gửi mã băm) và làm hạt giống identicon/chữ viết tắt khi không có Id.</summary>
        public string? Email
        {
            get { return (string?)GetValue(EmailProperty); }
            set { SetValue(EmailProperty, value); }
        }
        public static readonly DependencyProperty EmailProperty = DependencyProperty.Register(nameof(Email), typeof(string),
            typeof(Gravatar), new PropertyMetadata(null, OnAnyChanged));

        /// <summary>Tên hiển thị – dùng để lấy chữ viết tắt ("Nguyễn Văn An" → "NA") khi Fallback = Initials.</summary>
        public string? DisplayName
        {
            get { return (string?)GetValue(DisplayNameProperty); }
            set { SetValue(DisplayNameProperty, value); }
        }
        public static readonly DependencyProperty DisplayNameProperty = DependencyProperty.Register(nameof(DisplayName), typeof(string),
            typeof(Gravatar), new PropertyMetadata(null, OnAnyChanged));

        /// <summary>Chữ viết tắt đặt thẳng (ưu tiên hơn DisplayName/Email).</summary>
        public string? Initials
        {
            get { return (string?)GetValue(InitialsProperty); }
            set { SetValue(InitialsProperty, value); }
        }
        public static readonly DependencyProperty InitialsProperty = DependencyProperty.Register(nameof(Initials), typeof(string),
            typeof(Gravatar), new PropertyMetadata(null, OnAnyChanged));

        /// <summary>Hiện gì khi không có ảnh: Identicon (mặc định), Initials hoặc None.</summary>
        public GravatarFallback Fallback
        {
            get { return (GravatarFallback)GetValue(FallbackProperty); }
            set { SetValue(FallbackProperty, value); }
        }
        public static readonly DependencyProperty FallbackProperty = DependencyProperty.Register(nameof(Fallback), typeof(GravatarFallback),
            typeof(Gravatar), new PropertyMetadata(GravatarFallback.Identicon, OnAnyChanged));

        /// <summary>Square (mặc định), Rounded (theo CornerRadius) hoặc Circle.</summary>
        public GravatarShape Shape
        {
            get { return (GravatarShape)GetValue(ShapeProperty); }
            set { SetValue(ShapeProperty, value); }
        }
        public static readonly DependencyProperty ShapeProperty = DependencyProperty.Register(nameof(Shape), typeof(GravatarShape),
            typeof(Gravatar), new PropertyMetadata(GravatarShape.Square, (d, _) => ((Gravatar)d).UpdateSizeDependentValues()));

        /// <summary>Bán kính bo góc khi Shape = Rounded (mặc định 6).</summary>
        public CornerRadius CornerRadius
        {
            get { return (CornerRadius)GetValue(CornerRadiusProperty); }
            set { SetValue(CornerRadiusProperty, value); }
        }
        public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius),
            typeof(Gravatar), new PropertyMetadata(new CornerRadius(6), (d, _) => ((Gravatar)d).UpdateSizeDependentValues()));

        /// <summary>Cạnh ảnh (px). Style mặc định bind Width/Height theo Size (đặt Width/Height trực tiếp vẫn được ưu tiên). Mặc định 72.</summary>
        public double Size
        {
            get { return (double)GetValue(SizeProperty); }
            set { SetValue(SizeProperty, value); }
        }
        public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(nameof(Size), typeof(double),
            typeof(Gravatar), new PropertyMetadata(72d), v => v is double d && d >= 0 && !double.IsInfinity(d));

        /// <summary>Có tải ảnh từ gravatar.com theo Email không (mặc định true). Tắt khi ứng dụng chạy offline hoặc không muốn gửi mã băm email ra ngoài.</summary>
        public bool UseGravatarService
        {
            get { return (bool)GetValue(UseGravatarServiceProperty); }
            set { SetValue(UseGravatarServiceProperty, value); }
        }
        public static readonly DependencyProperty UseGravatarServiceProperty = DependencyProperty.Register(nameof(UseGravatarService), typeof(bool),
            typeof(Gravatar), new PropertyMetadata(true, OnAnyChanged));

        /// <summary>Mức nội dung cho phép của Gravatar: g (mặc định), pg, r, x.</summary>
        public string Rating
        {
            get { return (string)GetValue(RatingProperty); }
            set { SetValue(RatingProperty, value); }
        }
        public static readonly DependencyProperty RatingProperty = DependencyProperty.Register(nameof(Rating), typeof(string),
            typeof(Gravatar), new PropertyMetadata("g", OnAnyChanged));

        /// <summary>Nền của chữ viết tắt; null (mặc định) = màu tự sinh theo Id/Email/DisplayName (cùng màu identicon).</summary>
        public Brush? InitialsBackground
        {
            get { return (Brush?)GetValue(InitialsBackgroundProperty); }
            set { SetValue(InitialsBackgroundProperty, value); }
        }
        public static readonly DependencyProperty InitialsBackgroundProperty = DependencyProperty.Register(nameof(InitialsBackground), typeof(Brush),
            typeof(Gravatar), new PropertyMetadata(null, OnAnyChanged));

        /// <summary>Màu chữ viết tắt (mặc định trắng).</summary>
        public Brush InitialsForeground
        {
            get { return (Brush)GetValue(InitialsForegroundProperty); }
            set { SetValue(InitialsForegroundProperty, value); }
        }
        public static readonly DependencyProperty InitialsForegroundProperty = DependencyProperty.Register(nameof(InitialsForeground), typeof(Brush),
            typeof(Gravatar), new PropertyMetadata(Brushes.White));

        // ================================ Giá trị chỉ đọc (template bind vào) ================================

        private static readonly DependencyPropertyKey ActualImageBrushPropertyKey = DependencyProperty.RegisterReadOnly(nameof(ActualImageBrush), typeof(Brush),
            typeof(Gravatar), new PropertyMetadata(null));
        public static readonly DependencyProperty ActualImageBrushProperty = ActualImageBrushPropertyKey.DependencyProperty;
        /// <summary>Ảnh đang hiển thị (Source hoặc ảnh Gravatar) dưới dạng ImageBrush; null khi đang hiện Fallback.</summary>
        public Brush? ActualImageBrush => (Brush?)GetValue(ActualImageBrushProperty);

        private static readonly DependencyPropertyKey HasImagePropertyKey = DependencyProperty.RegisterReadOnly(nameof(HasImage), typeof(bool),
            typeof(Gravatar), new PropertyMetadata(false));
        public static readonly DependencyProperty HasImageProperty = HasImagePropertyKey.DependencyProperty;
        /// <summary>true khi đang hiện ảnh (Source hoặc Gravatar).</summary>
        public bool HasImage => (bool)GetValue(HasImageProperty);

        private static readonly DependencyPropertyKey IsLoadingPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsLoading), typeof(bool),
            typeof(Gravatar), new PropertyMetadata(false));
        public static readonly DependencyProperty IsLoadingProperty = IsLoadingPropertyKey.DependencyProperty;
        /// <summary>true khi đang tải ảnh Gravatar (Fallback vẫn hiển thị trong lúc chờ).</summary>
        public bool IsLoading => (bool)GetValue(IsLoadingProperty);

        private static readonly DependencyPropertyKey ActualInitialsPropertyKey = DependencyProperty.RegisterReadOnly(nameof(ActualInitials), typeof(string),
            typeof(Gravatar), new PropertyMetadata(null));
        public static readonly DependencyProperty ActualInitialsProperty = ActualInitialsPropertyKey.DependencyProperty;
        /// <summary>Chữ viết tắt đang hiển thị; null khi không hiện chữ viết tắt.</summary>
        public string? ActualInitials => (string?)GetValue(ActualInitialsProperty);

        private static readonly DependencyPropertyKey ActualInitialsBackgroundPropertyKey = DependencyProperty.RegisterReadOnly(nameof(ActualInitialsBackground), typeof(Brush),
            typeof(Gravatar), new PropertyMetadata(null));
        public static readonly DependencyProperty ActualInitialsBackgroundProperty = ActualInitialsBackgroundPropertyKey.DependencyProperty;
        /// <summary>Nền thực tế của chữ viết tắt (InitialsBackground hoặc màu tự sinh).</summary>
        public Brush? ActualInitialsBackground => (Brush?)GetValue(ActualInitialsBackgroundProperty);

        private static readonly DependencyPropertyKey ActualCornerRadiusPropertyKey = DependencyProperty.RegisterReadOnly(nameof(ActualCornerRadius), typeof(CornerRadius),
            typeof(Gravatar), new PropertyMetadata(default(CornerRadius)));
        public static readonly DependencyProperty ActualCornerRadiusProperty = ActualCornerRadiusPropertyKey.DependencyProperty;
        /// <summary>Bán kính bo góc thực tế theo Shape và kích thước.</summary>
        public CornerRadius ActualCornerRadius => (CornerRadius)GetValue(ActualCornerRadiusProperty);

        private static readonly DependencyPropertyKey ActualInitialsFontSizePropertyKey = DependencyProperty.RegisterReadOnly(nameof(ActualInitialsFontSize), typeof(double),
            typeof(Gravatar), new PropertyMetadata(12d));
        public static readonly DependencyProperty ActualInitialsFontSizeProperty = ActualInitialsFontSizePropertyKey.DependencyProperty;
        /// <summary>Cỡ chữ viết tắt tự tính (~40% cạnh ngắn).</summary>
        public double ActualInitialsFontSize => (double)GetValue(ActualInitialsFontSizeProperty);

        /// <summary>Xoá bộ nhớ đệm ảnh Gravatar dùng chung (ví dụ sau khi người dùng đổi ảnh).</summary>
        public static void ClearCache() => GravatarImageCache.Clear();

        // ================================ Xử lý ================================

        private static void OnAnyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((Gravatar)d).Refresh();

        // Gom các thay đổi lúc nạp XAML: trước khi Initialized thì chưa làm gì (tránh tạo identicon/tải ảnh nhiều lần cho từng thuộc tính).
        protected override void OnInitialized(EventArgs e)
        {
            base.OnInitialized(e);
            UpdateSizeDependentValues();
            Refresh();
        }

        /// <summary>Tính lại nội dung hiển thị (gọi tự động khi thuộc tính đổi).</summary>
        public void Refresh()
        {
            if (!IsInitialized) return;
            int version = ++_loadVersion;

            // 1) Fallback luôn được dựng trước → có thứ để nhìn ngay, kể cả khi sau đó có ảnh.
            ApplyFallback();

            // 2) Ảnh người dùng tự cung cấp.
            if (Source != null)
            {
                SetImage(Source);
                SetValue(IsLoadingPropertyKey, false);
                return;
            }
            SetImage(null);

            // 3) Ảnh Gravatar theo Email (tải nền, không chặn UI).
            var email = Email?.Trim();
            if (UseGravatarService && !string.IsNullOrEmpty(email) && !DesignerProperties.GetIsInDesignMode(this))
            {
                _ = LoadGravatarAsync(email!, version);
            }
            else
            {
                SetValue(IsLoadingPropertyKey, false);
            }
        }

        private async Task LoadGravatarAsync(string email, int version)
        {
            int px = GetRequestPixelSize();
            var url = GravatarImageCache.BuildUrl(email, px, Rating);
            var task = GravatarImageCache.GetAsync(url, px);
            // Có sẵn trong đệm → gán ngay, không nháy Fallback.
            if (!task.IsCompleted) SetValue(IsLoadingPropertyKey, true);
            ImageSource? image;
            try { image = await task; }
            catch { image = null; }
            // await quay về luồng UI (SynchronizationContext của WPF). Email/Source đã đổi trong lúc tải → bỏ kết quả cũ.
            if (version != _loadVersion) return;
            SetValue(IsLoadingPropertyKey, false);
            if (image != null) SetImage(image);
        }

        // Xin ảnh đúng cỡ hiển thị theo DPI, làm tròn lên mốc cố định để các avatar cỡ gần nhau dùng chung một mục đệm.
        private int GetRequestPixelSize()
        {
            double dip = Math.Max(ActualWidth, ActualHeight);
            if (dip <= 0 || double.IsNaN(dip)) dip = Size > 0 ? Size : 80;
            double scale = 1;
            try { scale = VisualTreeHelper.GetDpi(this).DpiScaleX; } catch { /* chưa gắn vào cây hiển thị → giả định 96 DPI */ }
            int needed = (int)Math.Ceiling(dip * scale);
            int[] buckets = { 32, 48, 64, 80, 96, 128, 160, 200, 256, 320, 400, 512, 1024, 2048 };
            foreach (var b in buckets) if (b >= needed) return b;
            return 2048;
        }

        private void SetImage(ImageSource? image)
        {
            if (image == null)
            {
                SetValue(ActualImageBrushPropertyKey, null);
                SetValue(HasImagePropertyKey, false);
                return;
            }
            var brush = new ImageBrush(image) { Stretch = Stretch.UniformToFill };
            if (brush.CanFreeze) brush.Freeze();
            SetValue(ActualImageBrushPropertyKey, brush);
            SetValue(HasImagePropertyKey, true);
        }

        private void ApplyFallback()
        {
            string seed = FirstNonEmpty(Id, Email?.Trim().ToLowerInvariant(), DisplayName) ?? string.Empty;
            object? generated = null;
            string? initials = null;

            switch (Fallback)
            {
                case GravatarFallback.Initials:
                    initials = FirstNonEmpty(Initials, GetInitials(DisplayName), GetInitials(EmailLocalPart(Email)), GetInitials(Id));
                    // Không lấy được chữ nào → dùng identicon để không trống trơn.
                    if (initials == null && seed.Length > 0) generated = Generator?.GetGravatar(seed);
                    break;
                case GravatarFallback.Identicon:
                    if (seed.Length > 0) generated = Generator?.GetGravatar(seed);
                    break;
            }

            // Chỉ thay Content khi Content đang trống hoặc là identicon do control tự sinh lần trước.
            if (Content == null || ReferenceEquals(Content, _generatedContent))
            {
                _generatedContent = generated;
                SetCurrentValue(ContentProperty, generated);
            }

            SetValue(ActualInitialsPropertyKey, initials);
            Brush? background = null;
            if (initials != null)
            {
                background = InitialsBackground;
                if (background == null)
                {
                    var auto = new SolidColorBrush(GravatarGenerator.GetColor(seed.Length > 0 ? seed : initials));
                    auto.Freeze();
                    background = auto;
                }
            }
            SetValue(ActualInitialsBackgroundPropertyKey, background);
        }

        private void UpdateSizeDependentValues()
        {
            double side = Math.Min(ActualWidth, ActualHeight);
            if (side <= 0 || double.IsNaN(side)) side = Size;
            var radius = Shape switch
            {
                GravatarShape.Circle => new CornerRadius(side / 2),
                GravatarShape.Rounded => CornerRadius,
                _ => new CornerRadius(0),
            };
            SetValue(ActualCornerRadiusPropertyKey, radius);
            SetValue(ActualInitialsFontSizePropertyKey, Math.Max(8, side * 0.4));
        }

        private static string? FirstNonEmpty(params string?[] values)
        {
            foreach (var v in values) if (!string.IsNullOrWhiteSpace(v)) return v;
            return null;
        }

        private static string? EmailLocalPart(string? email)
        {
            if (string.IsNullOrWhiteSpace(email)) return null;
            var at = email.IndexOf('@');
            return at > 0 ? email.Substring(0, at) : email;
        }

        /// <summary>Lấy chữ viết tắt: chữ đầu của từ đầu và từ cuối ("Nguyễn Văn An" → "NA", "john.doe" → "JD", "admin" → "AD").</summary>
        // Dùng StringInfo để lấy trọn "ký tự nhìn thấy" (tránh cắt đôi ký tự tổ hợp/emoji).
        public static string? GetInitials(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var words = text.Split(new[] { ' ', '.', '_', '-', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return null;
            var culture = CultureInfo.CurrentCulture;
            string First(string w) => StringInfo.GetNextTextElement(w, 0).ToUpper(culture);
            if (words.Length == 1)
            {
                var info = new StringInfo(words[0]);
                return info.LengthInTextElements >= 2 ? info.SubstringByTextElements(0, 2).ToUpper(culture) : First(words[0]);
            }
            return First(words[0]) + First(words[^1]);
        }
    }
}
