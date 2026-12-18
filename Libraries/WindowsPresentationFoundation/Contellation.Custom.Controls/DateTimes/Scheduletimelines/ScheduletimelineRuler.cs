namespace Contellation.Custom.Controls
{
    // Thêm mới (yêu cầu "tích hợp TimeBars vào time line của Scheduletimelines" + "mượt hơn"):
    // thước thời gian của Scheduletimeline, vẽ bằng OnRender thay cho cây Border/StackPanel/TextBlock tạo lại mỗi lần kéo.
    // Gồm 3 tầng:
    //   1) nhãn mốc chính (ngày/tháng/năm...) – nhãn "dính" vào phần đang thấy của mốc;
    //   2) vạch + nhãn mốc phụ;
    //   3) (ShowTimeBar) dải tổng quan = TimeBar tích hợp: toàn bộ khoảng có công việc (đã gộp), khung vùng đang nhìn, vạch Now;
    //      bấm/kéo trên dải → nhảy tới (Scheduletimeline xử lý chuột).
    // Vạch SelectedTime (giữa vùng nhìn) + vạch Now vẽ xuyên thước. Mọi thứ đọc trực tiếp từ Owner → không binding khi kéo.
    /// <summary>Thước thời gian (kèm TimeBar tích hợp) của <see cref="Scheduletimeline"/>. Chỉ dùng trong template của Scheduletimeline.</summary>
    public class ScheduletimelineRuler : FrameworkElement
    {
        internal Scheduletimeline? Owner { get; set; }

        private const double NavigatorHeight = 10;
        private double RowHeight => (Owner?.LineHeight ?? 16) + 4;
        private bool ShowNavigator => Owner?.ShowTimeBar ?? false;

        public ScheduletimelineRuler()
        {
            // Nền trong suốt vẽ trong OnRender để cả vùng trống cũng nhận chuột (kéo/bấm).
            SnapsToDevicePixels = true;
        }

        protected override Size MeasureOverride(Size availableSize)
            => new Size(0, RowHeight * 2 + (ShowNavigator ? NavigatorHeight + 2 : 0));

        /// <summary>Điểm có nằm trên dải tổng quan không.</summary>
        internal bool IsInNavigator(Point p) => ShowNavigator && p.Y >= RowHeight * 2;

        // Khoảng thời gian của dải tổng quan: hợp của khoảng dữ liệu và vùng nhìn, thêm lề 2%.
        private (long Begin, long End) NavigatorRange()
        {
            var o = Owner!;
            long b = o.LeftEdge.Ticks, e = o.RightEdge.Ticks;
            if (o.DataBegin != null) b = Math.Min(b, o.DataBegin.Value.Ticks);
            if (o.DataEnd != null) e = Math.Max(e, o.DataEnd.Value.Ticks);
            long pad = Math.Max(1, (e - b) / 50);
            return (Scheduletimeline.Clamp(b - pad), Scheduletimeline.Clamp(e + pad));
        }

        internal DateTime NavigatorXToTime(double x)
        {
            var (b, e) = NavigatorRange();
            double w = Math.Max(1, ActualWidth);
            return new DateTime(Scheduletimeline.Clamp((long)(b + Math.Max(0, Math.Min(1, x / w)) * (e - b))));
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));
            var o = Owner;
            if (o == null || w <= 0) return;

            double rowH = RowHeight;
            var ticks = o.GetTicks(w);
            var gridPen = o.GridPen;
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h)));

            // Tầng 1: mốc chính – đường chia + nhãn canh giữa phần đang thấy của mốc.
            foreach (var m in ticks.Majors)
            {
                double x = Snap(m.X);
                if (x >= 0 && x <= w) dc.DrawLine(gridPen, new Point(x, 0), new Point(x, rowH * 2));
                var text = o.GetText(m.Label);
                double visL = Math.Max(0, m.X), visR = Math.Min(w, m.Right);
                double tw = text.WidthIncludingTrailingWhitespace;
                if (visR - visL < tw + 4) continue;
                double tx = (visL + visR - tw) / 2;
                dc.DrawText(text, new Point(tx, 2));
            }

            // Tầng 2: mốc phụ – vạch ngắn + nhãn canh giữa vạch, bỏ nhãn chồng nhau.
            double lastRight = double.NegativeInfinity;
            foreach (var m in ticks.Minors)
            {
                double x = Snap(m.X);
                dc.DrawLine(gridPen, new Point(x, rowH * 2 - 4), new Point(x, rowH * 2));
                var text = o.GetText(m.Label);
                double tw = text.WidthIncludingTrailingWhitespace;
                double tx = m.X - tw / 2;
                if (tx < lastRight + 2 || tx < 0 || tx + tw > w) continue;
                dc.DrawText(text, new Point(tx, rowH + 1));
                lastRight = tx + tw;
            }
            dc.DrawLine(gridPen, new Point(0, Snap(rowH * 2)), new Point(w, Snap(rowH * 2)));

            // Tầng 3: TimeBar tích hợp (dải tổng quan).
            if (ShowNavigator)
            {
                double top = rowH * 2 + 2, bottom = top + NavigatorHeight - 2;
                var (b, e) = NavigatorRange();
                double scale = w / Math.Max(1, e - b);
                var sel = o.SelectionBrush ?? Brushes.SteelBlue;

                dc.PushOpacity(0.15);
                dc.DrawRectangle(sel, null, new Rect(0, top, w, bottom - top));
                dc.Pop();

                // Khoảng có công việc (đã gộp sẵn khi dựng dữ liệu); gộp tiếp các khoảng < 1px khi vẽ.
                dc.PushOpacity(0.55);
                double runL = double.NaN, runR = double.NaN;
                foreach (var r in o.BusyRanges)
                {
                    double l = (r.Begin - b) * scale, rr = Math.Max(l + 1, (r.End - b) * scale);
                    if (!double.IsNaN(runR) && l <= runR + 1) { runR = Math.Max(runR, rr); continue; }
                    if (!double.IsNaN(runL)) dc.DrawRectangle(sel, null, new Rect(runL, top + 2, runR - runL, bottom - top - 4));
                    runL = l; runR = rr;
                }
                if (!double.IsNaN(runL)) dc.DrawRectangle(sel, null, new Rect(runL, top + 2, runR - runL, bottom - top - 4));
                dc.Pop();

                // Khung vùng đang nhìn.
                double vl = (o.LeftEdge.Ticks - b) * scale, vr = (o.RightEdge.Ticks - b) * scale;
                dc.DrawRectangle(null, o.GetPen("viewport", sel, 1.5), new Rect(vl, top, Math.Max(2, vr - vl), bottom - top));

                // Now trên dải.
                double nx = (o.Now.Ticks - b) * scale;
                if (nx >= 0 && nx <= w) dc.DrawLine(o.NowPen, new Point(Snap(nx), top), new Point(Snap(nx), bottom));
            }

            // Vạch Now và SelectedTime xuyên tầng 1–2.
            double nowX = o.TimeToX(o.Now, w);
            if (nowX >= 0 && nowX <= w) dc.DrawLine(o.NowPen, new Point(Snap(nowX), 0), new Point(Snap(nowX), rowH * 2));
            if (ShowNavigator && o.SelectedTime != default)
            {
                double sx = Snap(o.TimeToX(o.SelectedTime, w));
                if (sx >= 0 && sx <= w)
                {
                    // Tam giác nhỏ ở đáy thước đánh dấu thời điểm chọn (thay cho khung chọn giữa của TimeBar cũ).
                    var tri = new StreamGeometry();
                    using (var ctx = tri.Open())
                    {
                        ctx.BeginFigure(new Point(sx - 5, rowH * 2), true, true);
                        ctx.LineTo(new Point(sx + 5, rowH * 2), false, false);
                        ctx.LineTo(new Point(sx, rowH * 2 - 6), false, false);
                    }
                    tri.Freeze();
                    dc.DrawGeometry(o.SelectionBrush ?? Brushes.SteelBlue, null, tri);
                }
            }
            dc.Pop();
        }

        // Canh nửa pixel cho đường 1px sắc nét (không nhoè 2px).
        private static double Snap(double x) => Math.Round(x) + 0.5;
    }
}
