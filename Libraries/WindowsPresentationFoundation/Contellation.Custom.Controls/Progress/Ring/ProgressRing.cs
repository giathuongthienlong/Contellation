using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;

namespace Contellation.Custom.Controls
{
    public class ProgressRing : System.Windows.Controls.Control
    {
        // Thêm DefaultStyleKey để template từ theme được áp (thiếu thì ProgressRing không hiển thị khi chỉ dùng theme Generic.xaml).
        static ProgressRing()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(ProgressRing), new FrameworkPropertyMetadata(typeof(ProgressRing)));
        }

        /// <summary>
        /// Gets or sets the progress.
        /// </summary>
        public double Progress
        {
            get { return (double)GetValue(ProgressProperty); }
            set { SetValue(ProgressProperty, value); }
        }
        /// <summary>Identifies the <see cref="Progress"/> dependency property.</summary>
        public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(nameof(Progress),
            typeof(double), typeof(ProgressRing), new PropertyMetadata(50d, OnProgressChanged));

        /// <summary>
        /// Gets or sets a value indicating whether <see cref="ProgressRing"/> shows actual values (<see langword="false"/>)
        /// or generic, continuous progress feedback.
        /// </summary>
        public bool IsIndeterminate
        {
            get { return (bool)GetValue(IsIndeterminateProperty); }
            set { SetValue(IsIndeterminateProperty, value); }
        }
        /// <summary>Identifies the <see cref="IsIndeterminate"/> dependency property.</summary>
        public static readonly DependencyProperty IsIndeterminateProperty = DependencyProperty.Register(nameof(IsIndeterminate),
            typeof(bool), typeof(ProgressRing), new PropertyMetadata(false));

        /// <summary>
        /// Gets or sets the <see cref="Arc.EndAngle"/>.
        /// </summary>
        public double EngAngle
        {
            get { return (double)GetValue(EngAngleProperty); }
            set { SetValue(EngAngleProperty, value); }
        }
        /// <summary>Identifies the <see cref="EngAngle"/> dependency property.</summary>
        public static readonly DependencyProperty EngAngleProperty = DependencyProperty.Register(nameof(EngAngle),
            typeof(double), typeof(ProgressRing), new PropertyMetadata(180.0d));

        /// <summary>
        /// Gets the <see cref="Arc.EndAngle"/> when <see cref="IsIndeterminate"/> is <see langword="true"/>.
        /// </summary>
        public double IndeterminateAngle
        {
            get { return (double)GetValue(IndeterminateAngleProperty); }
            internal set { SetValue(IndeterminateAngleProperty, value); }
        }
        /// <summary>Identifies the <see cref="IndeterminateAngle"/> dependency property.</summary>
        public static readonly DependencyProperty IndeterminateAngleProperty = DependencyProperty.Register(nameof(IndeterminateAngle),
            typeof(double), typeof(ProgressRing), new PropertyMetadata(180.0d));

        /// <summary>
        /// Gets background ring fill.
        /// </summary>
        public Brush CoverRingStroke
        {
            get { return (Brush)GetValue(CoverRingStrokeProperty); }
            internal set { SetValue(CoverRingStrokeProperty, value); }
        }
        /// <summary>Identifies the <see cref="CoverRingStroke"/> dependency property.</summary>
        public static readonly DependencyProperty CoverRingStrokeProperty = DependencyProperty.RegisterAttached(nameof(CoverRingStroke),
            typeof(Brush), typeof(ProgressRing), new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.AffectsRender
                | FrameworkPropertyMetadataOptions.SubPropertiesDoNotAffectRender | FrameworkPropertyMetadataOptions.Inherits));

        /// <summary>
        /// Gets background ring visibility.
        /// </summary>
        public System.Windows.Visibility CoverRingVisibility
        {
            get { return (System.Windows.Visibility)GetValue(CoverRingVisibilityProperty); }
            internal set { SetValue(CoverRingVisibilityProperty, value); }
        }
        /// <summary>Identifies the <see cref="CoverRingVisibility"/> dependency property.</summary>
        public static readonly DependencyProperty CoverRingVisibilityProperty = DependencyProperty.Register(nameof(CoverRingVisibility),
            typeof(System.Windows.Visibility), typeof(ProgressRing), new PropertyMetadata(System.Windows.Visibility.Visible));

        /// <summary>
        /// Re-draws <see cref="Arc.EndAngle"/> depending on <see cref="Progress"/>.
        /// </summary>
        protected void UpdateProgressAngle()
        {
            var percentage = Progress;

            if (percentage > 100) { percentage = 100; }

            if (percentage < 0) { percentage = 0; }

            // (360 / 100) * percentage
            var endAngle = 3.6d * percentage;

            if (endAngle >= 360) { endAngle = 359; }

            SetCurrentValue(EngAngleProperty, endAngle);
        }

        /// <summary>
        /// Validates the entered <see cref="Progress"/> and redraws the <see cref="Arc"/>.
        /// </summary>
        protected static void OnProgressChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not ProgressRing control) { return; }

            control.UpdateProgressAngle();
        }
    }
}
