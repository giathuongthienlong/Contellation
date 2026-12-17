using Contellation.Custom.Enums.Control;
using Contellation.Custom.Structs;

namespace Contellation.Custom.Controls
{
    public class ComparerGenerator
    {
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): TypeCodeDic → _typeCodeDic. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private static readonly Dictionary<Type, ComparerTypeCode> _typeCodeDic = new()
        {
            [typeof(DateTimeRange)] = ComparerTypeCode.DateTimeRange,
        };

        public static IComparer<T> GetComparer<T>()
        {
            if (_typeCodeDic.TryGetValue(typeof(T), out var comparerType))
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
