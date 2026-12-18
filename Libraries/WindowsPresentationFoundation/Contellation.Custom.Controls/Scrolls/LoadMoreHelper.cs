using System.Collections;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Hàm dùng chung cho tính năng LoadMore (ComboBox, CheckComboBox, GridComboBox, DataGrid)
    /// và cho việc lấy chữ hiển thị của một mục.
    /// </summary>
    internal static class LoadMoreHelper
    {
        /// <summary>
        /// <see langword="true"/> khi <paramref name="scrollViewer"/> đã cuộn tới gần cuối, hoặc nội dung chưa đủ dài để cuộn.
        /// </summary>
        /// <param name="scrollViewer">ScrollViewer của danh sách.</param>
        /// <param name="threshold">Khoảng cách còn lại tới cuối (đơn vị cuộn: px, hoặc số dòng khi cuộn theo dòng).</param>
        // Ghi rõ System.Windows.Controls.ScrollViewer: từ khi có lớp Contellation.Custom.Controls.ScrollViewer (cuộn quán tính), tên ngắn 'ScrollViewer' trong namespace này trỏ sang lớp mới → ép kiểu ScrollViewer gốc của template sẽ ra null / sai kiểu interface.
        public static bool IsNearEnd(System.Windows.Controls.ScrollViewer scrollViewer, double threshold)
        {
            if (scrollViewer.ExtentHeight <= 0) { return true; }

            double remaining = scrollViewer.ExtentHeight - (scrollViewer.VerticalOffset + scrollViewer.ViewportHeight);
            return remaining <= Math.Max(0, threshold);
        }

        /// <summary>
        /// Lấy <see cref="ScrollViewer"/> nguồn của sự kiện ScrollChanged, bỏ qua ScrollViewer bên trong TextBox (ô tìm kiếm).
        /// </summary>
        // Ghi rõ System.Windows.Controls.ScrollViewer: từ khi có lớp Contellation.Custom.Controls.ScrollViewer (cuộn quán tính), tên ngắn 'ScrollViewer' trong namespace này trỏ sang lớp mới → ép kiểu ScrollViewer gốc của template sẽ ra null / sai kiểu interface.
        public static System.Windows.Controls.ScrollViewer? GetListScrollViewer(ScrollChangedEventArgs e)
        {
            // Ghi rõ System.Windows.Controls.ScrollViewer: từ khi có lớp Contellation.Custom.Controls.ScrollViewer (cuộn quán tính), tên ngắn 'ScrollViewer' trong namespace này trỏ sang lớp mới → ép kiểu ScrollViewer gốc của template sẽ ra null / sai kiểu interface.
            if (e.OriginalSource is not System.Windows.Controls.ScrollViewer scrollViewer) { return null; }
            if (scrollViewer.TemplatedParent is TextBoxBase) { return null; }

            return scrollViewer;
        }

        /// <summary>
        /// Chữ hiển thị của một mục: theo <paramref name="memberPath"/> (hỗ trợ đường dẫn có dấu chấm, ví dụ "Customer.Name"),
        /// nếu không có thì <see cref="object.ToString"/>.
        /// </summary>
        public static string GetItemText(object? item, string? memberPath)
        {
            if (item is null) { return string.Empty; }
            if (string.IsNullOrWhiteSpace(memberPath)) { return item.ToString() ?? string.Empty; }

            object? current = item;
            foreach (string part in memberPath.Split('.'))
            {
                if (current is null) { return string.Empty; }

                if (current is System.Data.DataRowView rowView)
                {
                    current = rowView.Row.Table.Columns.Contains(part) ? rowView[part] : null;
                    continue;
                }

                PropertyInfo? property = current.GetType().GetProperty(part, BindingFlags.Public | BindingFlags.Instance);
                current = property?.GetValue(current);
            }

            return current?.ToString() ?? string.Empty;
        }

        /// <summary>Kiểm tra danh sách có chứa mục (an toàn với <see langword="null"/>).</summary>
        public static bool Contains(IList? list, object? item) => list is not null && item is not null && list.Contains(item);
    }
}
