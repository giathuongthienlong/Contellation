using System.Windows.Input;

namespace Contellation.Custom.Controls
{
    // Thêm mới (viết lại Scheduletimeline cho mượt): vùng dữ liệu tự vẽ bằng OnRender.
    //  - Thay cho StackPanel + Border/Grid/TextBlock/Path cho từng công việc (tạo lại toàn bộ mỗi lần kéo, kể cả dòng khuất).
    //  - Ảo hoá dọc: chỉ vẽ các dòng giao với [VerticalOffset, VerticalOffset + chiều cao].
    //  - Ảo hoá ngang: công việc sắp theo Begin; tìm nhị phân công việc đầu tiên có thể giao vùng nhìn (Begin ≥ LeftEdge − thời lượng dài nhất).
    //  - Brush/Pen/FormattedText lấy từ bộ đệm của Owner → không cấp phát trong vòng lặp vẽ (trừ vài hình học nhỏ).
    //  - Quy tắc hiển thị chữ giữ như bản cũ: duyệt công việc từ phải sang trái, chỉ vẽ chữ nếu không đè lên công việc kế tiếp;
    //    công việc tràn mép trái/phải hiện "<-" / "->"; công việc hẹp (≤ 6px) vẽ dấu "I" và tên bên cạnh.
    /// <summary>Vùng dữ liệu của <see cref="Scheduletimeline"/>. Chỉ dùng trong template của Scheduletimeline.</summary>
    public class ScheduletimelineSurface : FrameworkElement
    {
        internal Scheduletimeline? Owner { get; set; }

        private Scheduletimeline.JobInfo? _hoverJob;

        public ScheduletimelineSurface()
        {
            SnapsToDevicePixels = true;
            Focusable = false;
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));
            var o = Owner;
            if (o == null || w <= 0 || h <= 0) return;
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h)));

            // Lưới dọc: dùng lại vạch đã tính cho thước (cùng khung hình → cùng bộ đệm).
            var ticks = o.GetTicks(w);
            var grid = o.GridPen;
            foreach (var m in ticks.Majors)
            {
                if (m.X < 0 || m.X > w) continue;
                double x = Snap(m.X);
                dc.DrawLine(grid, new Point(x, 0), new Point(x, h));
            }
            dc.PushOpacity(0.5);
            foreach (var m in ticks.Minors)
            {
                double x = Snap(m.X);
                dc.DrawLine(grid, new Point(x, 0), new Point(x, h));
            }
            dc.Pop();

            // Dòng + công việc (chỉ phần đang thấy).
            double offset = o.VerticalOffset;
            var rows = o.Rows;
            int first = FirstVisibleRow(rows, offset);
            long left = o.LeftEdge.Ticks, right = o.RightEdge.Ticks;
            double pxPerTick = w / Math.Max(1, right - left);
            for (int i = first; i < rows.Count; i++)
            {
                var row = rows[i];
                double top = row.Top - offset;
                if (top > h) break;
                double bottom = Snap(top + row.Height);
                dc.DrawLine(grid, new Point(0, bottom), new Point(w, bottom));
                DrawRow(dc, o, row, top, w, left, right, pxPerTick);
            }

            // Vạch Now + vạch thời điểm chọn (TimeBar tích hợp) xuyên vùng dữ liệu.
            double nowX = o.TimeToX(o.Now, w);
            if (nowX >= 0 && nowX <= w) dc.DrawLine(o.NowPen, new Point(Snap(nowX), 0), new Point(Snap(nowX), h));
            if (o.ShowTimeBar && o.SelectedTime != default)
            {
                double sx = o.TimeToX(o.SelectedTime, w);
                if (sx >= 0 && sx <= w) dc.DrawLine(o.SelectedPen, new Point(Snap(sx), 0), new Point(Snap(sx), h));
            }
            dc.Pop();
        }

        private void DrawRow(DrawingContext dc, Scheduletimeline o, Scheduletimeline.RowInfo row, double top, double w,
            long left, long right, double pxPerTick)
        {
            var jobs = row.Jobs;
            if (jobs.Length == 0) return;
            double line = o.LineHeight;
            double barTop = top + 2 + (row.HasUp ? line : 0);
            double barH = line + 4;

            // Công việc cuối cùng có Begin < RightEdge (tìm nhị phân), rồi đi lùi tới khi Begin < LeftEdge − thời lượng dài nhất.
            int hi = UpperBound(jobs, right) - 1;
            long stopBefore = left - row.MaxDurationTicks;
            double nextLeft = double.PositiveInfinity; // mép trái công việc đã vẽ ở bên phải (để tránh chữ đè lên nhau)
            for (int j = hi; j >= 0; j--)
            {
                var info = jobs[j];
                var job = info.Job;
                long b = job.Begin.Ticks, e = job.End.Ticks;
                if (b < stopBefore) break;
                if (e <= left) continue;

                double xb = (b - left) * pxPerTick;
                double xe = (e - left) * pxPerTick;
                double width = xe - xb;
                bool hovered = ReferenceEquals(info, _hoverJob);

                if (width > 6)
                {
                    // Cắt phần ngoài vùng nhìn (giữ bo góc ở phần trong) – tránh vẽ hình chữ nhật dài hàng triệu px khi zoom sâu.
                    double x1 = Math.Max(-4, xb), x2 = Math.Min(w + 4, xe);
                    var rect = new Rect(x1, barTop, Math.Max(1, x2 - x1), barH);
                    dc.DrawRoundedRectangle(info.Fill, hovered ? o.HoverPen : o.GridPen, rect, 4, 4);

                    if (info.Name != null)
                    {
                        string? prefix = xb < 0 ? "<-" : null, suffix = xe > w ? "->" : null;
                        var text = (prefix == null && suffix == null) ? info.Name : o.GetText(prefix + info.Job.Name + suffix);
                        dc.PushClip(new RectangleGeometry(new Rect(Math.Max(0, x1) + 2, barTop, Math.Max(0, Math.Min(w, x2) - Math.Max(0, x1) - 4), barH)));
                        dc.DrawText(text, new Point(Math.Max(0, x1) + 4, barTop + 2));
                        dc.Pop();
                    }
                }
                else
                {
                    // Công việc rất ngắn: dấu "I" (như Path cũ) + tên bên phải nếu còn chỗ trước công việc kế tiếp.
                    var pen = o.GetPen("job-mark:" + info.Stroke.GetHashCode(), info.Stroke, 2);
                    double cx = Snap(xb + 3);
                    dc.DrawLine(hovered ? o.HoverPen : pen, new Point(cx, barTop), new Point(cx, barTop + barH));
                    dc.DrawLine(pen, new Point(cx - 3, barTop), new Point(cx + 3, barTop));
                    dc.DrawLine(pen, new Point(cx - 3, barTop + barH), new Point(cx + 3, barTop + barH));
                    if (info.Name != null && xb + 8 + info.Name.WidthIncludingTrailingWhitespace <= Math.Min(nextLeft, w))
                        dc.DrawText(info.Name, new Point(xb + 8, barTop + 2));
                }

                // Chữ trên/dưới thanh: chỉ vẽ khi không tràn sang công việc kế tiếp (giống bản cũ).
                double textX = Math.Max(0, xb);
                if (info.Up != null && textX + info.Up.WidthIncludingTrailingWhitespace + 8 <= nextLeft)
                    dc.DrawText(info.Up, new Point(textX, barTop - line));
                if (info.Down != null && textX + info.Down.WidthIncludingTrailingWhitespace + 8 <= nextLeft)
                    dc.DrawText(info.Down, new Point(textX, barTop + barH));

                nextLeft = Math.Min(nextLeft, xb);
            }
        }

        // Số công việc có Begin < ticks (jobs sắp theo Begin tăng dần).
        private static int UpperBound(Scheduletimeline.JobInfo[] jobs, long ticks)
        {
            int lo = 0, hi = jobs.Length;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (jobs[mid].Job.Begin.Ticks < ticks) lo = mid + 1; else hi = mid;
            }
            return lo;
        }

        private static int FirstVisibleRow(List<Scheduletimeline.RowInfo> rows, double offset)
        {
            int lo = 0, hi = rows.Count;
            while (lo < hi)
            {
                int mid = (lo + hi) >> 1;
                if (rows[mid].Top + rows[mid].Height <= offset) lo = mid + 1; else hi = mid;
            }
            return lo;
        }

        /// <summary>Công việc tại điểm p (toạ độ của Surface), null nếu không trúng.</summary>
        internal (TimelinerJob Job, TimelinerItem? Item)? HitTestJob(Point p)
        {
            var hit = HitTestInfo(p);
            return hit == null ? null : (hit.Value.Info.Job, hit.Value.Row.Item);
        }

        private (Scheduletimeline.JobInfo Info, Scheduletimeline.RowInfo Row)? HitTestInfo(Point p)
        {
            var o = Owner;
            if (o == null || ActualWidth <= 0) return null;
            double y = p.Y + o.VerticalOffset;
            var rows = o.Rows;
            int r = FirstVisibleRow(rows, y);
            if (r >= rows.Count || rows[r].Top > y) return null;
            var row = rows[r];
            double w = ActualWidth;
            long left = o.LeftEdge.Ticks, right = o.RightEdge.Ticks;
            double pxPerTick = w / Math.Max(1, right - left);
            // Duyệt từ phải sang trái như lúc vẽ → trúng công việc nằm trên cùng.
            int hi = UpperBound(row.Jobs, right) - 1;
            for (int j = hi; j >= 0; j--)
            {
                var info = row.Jobs[j];
                double xb = (info.Job.Begin.Ticks - left) * pxPerTick;
                double xe = (info.Job.End.Ticks - left) * pxPerTick;
                if (xe - xb <= 6) { xb -= 3; xe = xb + 12; } // công việc hẹp: vùng bấm rộng hơn cho dễ trúng
                if (p.X >= xb && p.X <= xe) return (info, row);
                if (xe < p.X - 1 && info.Job.Begin.Ticks < left - row.MaxDurationTicks) break;
            }
            return null;
        }

        // Thêm: viền nổi + con trỏ bàn tay khi trỏ vào công việc (biết được là bấm được). Chỉ vẽ lại khi công việc trỏ tới thay đổi.
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (e.LeftButton == MouseButtonState.Pressed) return;
            var hit = HitTestInfo(e.GetPosition(this))?.Info;
            if (ReferenceEquals(hit, _hoverJob)) return;
            _hoverJob = hit;
            Cursor = hit != null ? Cursors.Hand : null;
            InvalidateVisual();
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverJob == null) return;
            _hoverJob = null;
            Cursor = null;
            InvalidateVisual();
        }

        private static double Snap(double x) => Math.Round(x) + 0.5;
    }
}
