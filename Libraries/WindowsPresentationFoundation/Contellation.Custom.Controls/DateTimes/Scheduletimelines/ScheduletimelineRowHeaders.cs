using System.Windows.Controls;
using System.Windows.Input;

namespace Contellation.Custom.Controls
{
    // Thêm mới (viết lại Scheduletimeline cho mượt): cột tên dòng tự vẽ, cuộn cùng vùng dữ liệu (cùng VerticalOffset).
    // Bản cũ: StackPanel + Border/TextBlock tạo lại mỗi lần kéo ngang (dù tên dòng không đổi) và ScrollViewer riêng không đồng bộ
    // với vùng dữ liệu. ToolTip = Description của dòng đang trỏ (như cũ).
    /// <summary>Cột tên dòng của <see cref="Scheduletimeline"/>. Chỉ dùng trong template của Scheduletimeline.</summary>
    public class ScheduletimelineRowHeaders : FrameworkElement
    {
        internal Scheduletimeline? Owner { get; set; }

        private TimelinerItem? _tipItem;

        public ScheduletimelineRowHeaders()
        {
            SnapsToDevicePixels = true;
            ToolTipService.SetInitialShowDelay(this, 400);
        }

        // Rộng theo tên dài nhất (đã đo sẵn khi dựng dữ liệu).
        protected override Size MeasureOverride(Size availableSize) => new Size(Owner?.RowHeaderWidth ?? 0, 0);

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));
            var o = Owner;
            if (o == null || w <= 0 || h <= 0) return;
            dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h)));
            double offset = o.VerticalOffset;
            foreach (var row in o.Rows)
            {
                double top = row.Top - offset;
                if (top + row.Height < 0) continue;
                if (top > h) break;
                double bottom = Math.Round(top + row.Height) + 0.5;
                dc.DrawLine(o.GridPen, new Point(0, bottom), new Point(w, bottom));
                if (row.Name == null) continue;
                // Canh phải như bản cũ (TextAlignment.Right), canh giữa theo chiều dọc.
                double tx = w - 6 - row.Name.WidthIncludingTrailingWhitespace;
                dc.DrawText(row.Name, new Point(Math.Max(2, tx), top + (row.Height - row.Name.Height) / 2));
            }
            dc.Pop();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var o = Owner;
            if (o == null) return;
            double y = e.GetPosition(this).Y + o.VerticalOffset;
            var item = o.Rows.FirstOrDefault(r => y >= r.Top && y < r.Top + r.Height)?.Item;
            if (ReferenceEquals(item, _tipItem)) return;
            _tipItem = item;
            ToolTip = string.IsNullOrEmpty(item?.Description) ? null : item!.Description;
        }
    }
}
