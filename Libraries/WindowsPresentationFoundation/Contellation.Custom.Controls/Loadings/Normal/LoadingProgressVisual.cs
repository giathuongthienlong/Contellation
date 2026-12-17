using Contellation.Custom.Enums;

namespace Contellation.Custom.Controls
{
    // Thêm mới (yêu cầu tiến độ phần trăm cho Loadings): phần tử vẽ vòng/thanh tiến độ cho template có tiến độ của ui:Loading.
    // Vẽ bằng OnRender (một StreamGeometry nhỏ) thay vì Path + converter: không cần converter góc→hình học, đổi Progress chỉ vẽ lại
    // đúng phần tử này (AffectsRender), không tạo lại cây phần tử. Người dùng tự viết template vẫn dùng lại được phần tử này.
    /// <summary>Vòng hoặc thanh tiến độ (0..1) – dùng trong template có tiến độ của <see cref="Loading"/>.</summary>
    public class LoadingProgressVisual : FrameworkElement
    {
        /// <summary>Tiến độ 0..1 (giá trị ngoài khoảng được kẹp lại khi vẽ).</summary>
        public double Progress
        {
            get { return (double)GetValue(ProgressProperty); }
            set { SetValue(ProgressProperty, value); }
        }
        public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(nameof(Progress), typeof(double),
            typeof(LoadingProgressVisual), new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>Vòng tròn hay thanh ngang.</summary>
        public LoadingProgressShape Shape
        {
            get { return (LoadingProgressShape)GetValue(ShapeProperty); }
            set { SetValue(ShapeProperty, value); }
        }
        public static readonly DependencyProperty ShapeProperty = DependencyProperty.Register(nameof(Shape), typeof(LoadingProgressShape),
            typeof(LoadingProgressVisual), new FrameworkPropertyMetadata(LoadingProgressShape.Ring,
                FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>Độ dày nét vòng / chiều cao thanh (px).</summary>
        public double Thickness
        {
            get { return (double)GetValue(ThicknessProperty); }
            set { SetValue(ThicknessProperty, value); }
        }
        public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(nameof(Thickness), typeof(double),
            typeof(LoadingProgressVisual), new FrameworkPropertyMetadata(4d,
                FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>Màu phần đã xong.</summary>
        public Brush? Fill
        {
            get { return (Brush?)GetValue(FillProperty); }
            set { SetValue(FillProperty, value); }
        }
        public static readonly DependencyProperty FillProperty = DependencyProperty.Register(nameof(Fill), typeof(Brush),
            typeof(LoadingProgressVisual), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>Màu rãnh nền (phần chưa xong). Null = không vẽ rãnh.</summary>
        public Brush? TrackBrush
        {
            get { return (Brush?)GetValue(TrackBrushProperty); }
            set { SetValue(TrackBrushProperty, value); }
        }
        public static readonly DependencyProperty TrackBrushProperty = DependencyProperty.Register(nameof(TrackBrush), typeof(Brush),
            typeof(LoadingProgressVisual), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        // Thanh ngang: chiều cao mong muốn = Thickness (rộng theo layout). Vòng: không đòi kích thước, để Width/Height (= Size) quyết định.
        protected override Size MeasureOverride(Size availableSize)
            => Shape == LoadingProgressShape.Bar ? new Size(0, Math.Max(0, Thickness)) : new Size(0, 0);

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            if (w <= 0 || h <= 0) return;
            double p = double.IsNaN(Progress) ? 0 : Math.Max(0, Math.Min(1, Progress));
            double t = Math.Max(0.5, Thickness);

            if (Shape == LoadingProgressShape.Bar)
            {
                // Thanh: bo tròn hai đầu bằng bán kính = nửa độ dày.
                double barH = Math.Min(t, h), y = (h - barH) / 2, r = barH / 2;
                if (TrackBrush != null) dc.DrawRoundedRectangle(TrackBrush, null, new Rect(0, y, w, barH), r, r);
                if (Fill != null && p > 0) dc.DrawRoundedRectangle(Fill, null, new Rect(0, y, Math.Max(barH, w * p), barH), r, r);
                return;
            }

            // Vòng: tâm giữa phần tử, bán kính trừ nửa nét để nét không bị cắt.
            double size = Math.Min(w, h);
            double radius = (size - t) / 2;
            if (radius <= 0) return;
            var center = new Point(w / 2, h / 2);

            if (TrackBrush != null)
            {
                // Pen tạo mới mỗi lần vẽ là rẻ (chỉ vẽ lại khi Progress/màu đổi); đóng băng để WPF không phải theo dõi thay đổi.
                var trackPen = new Pen(TrackBrush, t);
                if (trackPen.CanFreeze) trackPen.Freeze();
                dc.DrawEllipse(null, trackPen, center, radius, radius);
            }

            if (Fill == null || p <= 0) return;
            var pen = new Pen(Fill, t) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            if (pen.CanFreeze) pen.Freeze();

            if (p >= 0.9999)
            {
                dc.DrawEllipse(null, pen, center, radius, radius);
                return;
            }

            // Cung bắt đầu ở 12 giờ, chạy theo chiều kim đồng hồ.
            double angle = p * 2 * Math.PI;
            var start = new Point(center.X, center.Y - radius);
            var end = new Point(center.X + radius * Math.Sin(angle), center.Y - radius * Math.Cos(angle));
            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(start, false, false);
                ctx.ArcTo(end, new Size(radius, radius), 0, p > 0.5, SweepDirection.Clockwise, true, false);
            }
            geometry.Freeze();
            dc.DrawGeometry(null, pen, geometry);
        }
    }
}
