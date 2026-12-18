using Contellation.Custom.Structs;

namespace Contellation.Custom.Controls
{
    // Giữ để tương thích (rà soát controls): bản trùng tên với DateTimes.TimeBar.DateTimeRangeComparer (bản TimeBar dùng thật).
    [Obsolete("Dùng Contellation.Custom.Controls.DateTimes.TimeBar.DateTimeRangeComparer (thứ tự toàn phần).")]
    public class DateTimeRangeComparer : IComparer<DateTimeRange>
    {
        public int Compare(DateTimeRange x, DateTimeRange y)
        {
            // Sửa: bản cũ trả 0 cho mọi khoảng lồng/chồng nhau → SortedSet coi là trùng và bỏ mất phần tử.
            // Nay so theo Start rồi End giống bản TimeBar.
            int c = x.Start.CompareTo(y.Start);
            return c != 0 ? c : x.End.CompareTo(y.End);
        }
    }
}
