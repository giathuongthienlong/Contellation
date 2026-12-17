using Contellation.Custom.Enums.Control;
using Contellation.Custom.Structs;

namespace Contellation.Custom.Controls
{
    public class ComparerGenerator
    {
        private static readonly Dictionary<Type, ComparerTypeCode> TypeCodeDic = new()
        {
            [typeof(DateTimeRange)] = ComparerTypeCode.DateTimeRange,
        };

        public static IComparer<T> GetComparer<T>()
        {
            if (TypeCodeDic.TryGetValue(typeof(T), out var comparerType))
            {
                if (comparerType == ComparerTypeCode.DateTimeRange)
                {
                    // Sửa (rà soát controls): ghi rõ bản trong DateTimes.TimeBar — tên ngắn trỏ nhầm bản cũ ở namespace Controls
                    // (so sánh sai, làm SortedSet của TimeBar bỏ mất các khoảng chồng nhau).
                    return (IComparer<T>)new DateTimes.TimeBar.DateTimeRangeComparer();
                }

                return null;
            }

            return null;
        }
    }
}
