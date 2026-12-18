using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Contellation.Icons
{
    /// <summary>
    /// Control hiển thị biểu tượng từ mọi bộ font (Font Awesome, Material Design, Fluent).
    /// <code>
    /// &lt;icons:Icon Kind="fa:Star"/&gt;
    /// &lt;icons:Icon Kind="mdi:AccountCircle" Size="24" Foreground="Orange"/&gt;
    /// &lt;icons:Icon Kind="fluent:Home24" Spin="True"/&gt;
    /// &lt;icons:Icon Kind="{x:Static icons:FontAwesomeIcon.Gear}"/&gt;
    /// </code>
    /// Màu (<see cref="TextBlock.Foreground"/>) và cỡ chữ được kế thừa từ phần tử cha, nên biểu tượng đặt trong Button,
    /// MenuItem... tự theo giao diện sáng/tối của control; chỉ cần đặt <see cref="Size"/> khi muốn cỡ riêng.
    /// </summary>
    public class Icon : TextBlock
    {
        /// <summary>Biểu tượng: chuỗi ("fa:Star"), <see cref="IconGlyph"/> hoặc một enum biểu tượng.</summary>
        public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
            nameof(Kind), typeof(object), typeof(Icon), new PropertyMetadata(null, OnKindChanged));

        private static readonly DependencyPropertyKey GlyphPropertyKey = DependencyProperty.RegisterReadOnly(
            nameof(Glyph), typeof(IconGlyph), typeof(Icon), new PropertyMetadata(IconGlyph.Empty));

        /// <summary>Biểu tượng đã phân tích từ <see cref="Kind"/> (chỉ đọc).</summary>
        public static readonly DependencyProperty GlyphProperty = GlyphPropertyKey.DependencyProperty;

        /// <summary>Kích thước (px). Mặc định NaN = theo FontSize kế thừa từ phần tử cha.</summary>
        public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
            nameof(Size), typeof(double), typeof(Icon), new PropertyMetadata(double.NaN, OnSizeChanged),
            value => value is double d && (double.IsNaN(d) || d > 0));

        /// <summary>Quay liên tục.</summary>
        public static readonly DependencyProperty SpinProperty = DependencyProperty.Register(
            nameof(Spin), typeof(bool), typeof(Icon), new PropertyMetadata(false, (d, _) => ((Icon)d).UpdateSpin()));

        /// <summary>Thời gian một vòng quay (giây).</summary>
        public static readonly DependencyProperty SpinDurationProperty = DependencyProperty.Register(
            nameof(SpinDuration), typeof(double), typeof(Icon), new PropertyMetadata(1.0, (d, _) => ((Icon)d).UpdateSpin()),
            value => value is double v && v > 0);

        /// <summary>Góc xoay cố định (độ).</summary>
        public static readonly DependencyProperty RotationProperty = DependencyProperty.Register(
            nameof(Rotation), typeof(double), typeof(Icon), new PropertyMetadata(0.0, (d, _) => ((Icon)d).UpdateTransform()));

        /// <summary>Lật ngang / dọc.</summary>
        public static readonly DependencyProperty FlipProperty = DependencyProperty.Register(
            nameof(Flip), typeof(IconFlip), typeof(Icon), new PropertyMetadata(IconFlip.None, (d, _) => ((Icon)d).UpdateTransform()));

        static Icon()
        {
            FontSizeProperty.OverrideMetadata(
                typeof(Icon),
                new FrameworkPropertyMetadata(TextBlock.FontSizeProperty.GetMetadata(typeof(TextBlock)).DefaultValue, OnFontSizeChanged));
        }

        private RotateTransform? _rotate;
        private ScaleTransform? _scale;

        public Icon()
        {
            TextAlignment = TextAlignment.Center;
            SetCurrentValue(MinWidthProperty, FontSize);
            Loaded += (_, _) => UpdateSpin();
            Unloaded += (_, _) => StopSpin();
        }

        public Icon(object kind)
            : this()
        {
            Kind = kind;
        }

        public object? Kind
        {
            get => GetValue(KindProperty);
            set => SetValue(KindProperty, value);
        }

        public IconGlyph Glyph => (IconGlyph)GetValue(GlyphProperty);

        public double Size
        {
            get => (double)GetValue(SizeProperty);
            set => SetValue(SizeProperty, value);
        }

        public bool Spin
        {
            get => (bool)GetValue(SpinProperty);
            set => SetValue(SpinProperty, value);
        }

        public double SpinDuration
        {
            get => (double)GetValue(SpinDurationProperty);
            set => SetValue(SpinDurationProperty, value);
        }

        public double Rotation
        {
            get => (double)GetValue(RotationProperty);
            set => SetValue(RotationProperty, value);
        }

        public IconFlip Flip
        {
            get => (IconFlip)GetValue(FlipProperty);
            set => SetValue(FlipProperty, value);
        }

        private static void OnKindChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var icon = (Icon)d;
            var glyph = IconFonts.ToGlyph(e.NewValue);
            icon.SetValue(GlyphPropertyKey, glyph);
            if (glyph.IsEmpty)
            {
                icon.SetCurrentValue(TextProperty, string.Empty);
                return;
            }

            icon.SetCurrentValue(FontFamilyProperty, IconFonts.GetFontFamily(glyph.Set));
            icon.SetCurrentValue(TextProperty, glyph.Text);
        }

        private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var size = (double)e.NewValue;
            if (double.IsNaN(size))
            {
                d.ClearValue(FontSizeProperty);
            }
            else
            {
                d.SetCurrentValue(FontSizeProperty, size);
            }
        }

        // Mọi biểu tượng rộng ít nhất 1 em (MinWidth = FontSize) để các biểu tượng cạnh nhau (menu, danh sách) thẳng hàng.
        private static void OnFontSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is double fontSize)
            {
                d.SetCurrentValue(MinWidthProperty, fontSize);
            }
        }

        private void EnsureTransform()
        {
            if (_rotate != null)
            {
                return;
            }

            _rotate = new RotateTransform();
            _scale = new ScaleTransform(1, 1);
            RenderTransform = new TransformGroup { Children = { _scale, _rotate } };
            RenderTransformOrigin = new Point(0.5, 0.5);
        }

        private void UpdateTransform()
        {
            if (_rotate == null && Rotation == 0 && Flip == IconFlip.None)
            {
                return;
            }

            EnsureTransform();
            _scale!.ScaleX = Flip == IconFlip.Horizontal || Flip == IconFlip.Both ? -1 : 1;
            _scale.ScaleY = Flip == IconFlip.Vertical || Flip == IconFlip.Both ? -1 : 1;
            UpdateSpin();
        }

        private void StopSpin()
        {
            _rotate?.BeginAnimation(RotateTransform.AngleProperty, null);
        }

        private void UpdateSpin()
        {
            if (!Spin)
            {
                if (_rotate != null)
                {
                    StopSpin();
                    _rotate.Angle = Rotation;
                }
                else if (Rotation != 0)
                {
                    EnsureTransform();
                    _rotate!.Angle = Rotation;
                }

                return;
            }

            if (!IsLoaded)
            {
                return; // bắt đầu quay khi Loaded
            }

            EnsureTransform();
            var from = Rotation;
            _rotate!.BeginAnimation(
                RotateTransform.AngleProperty,
                new DoubleAnimation(from, from + 360, new Duration(TimeSpan.FromSeconds(SpinDuration)))
                {
                    RepeatBehavior = RepeatBehavior.Forever,
                });
        }
    }
}
