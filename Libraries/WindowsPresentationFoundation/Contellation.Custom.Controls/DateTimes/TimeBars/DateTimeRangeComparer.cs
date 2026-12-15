using Contellation.Custom.Structs;

namespace Contellation.Custom.Controls.DateTimes.TimeBar
{
    public class DateTimeRangeComparer : IComparer<DateTimeRange>
    {
        public int Compare(DateTimeRange x, DateTimeRange y)
        {
            // Sửa: bộ so sánh cũ trả 0 cho mọi khoảng lồng/chồng nhau → SortedSet coi là trùng và bỏ mất khoảng (Hotspots thiếu).
            // Nay so theo Start rồi End (thứ tự toàn phần); chỉ khoảng giống hệt mới bị coi là trùng.
            int c = x.Start.CompareTo(y.Start);
            return c != 0 ? c : x.End.CompareTo(y.End);
        }
    }
}
