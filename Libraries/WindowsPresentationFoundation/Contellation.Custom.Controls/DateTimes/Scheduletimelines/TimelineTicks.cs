using Contellation.Custom.Controls.DateTimes.Scheduletimelines;
using TimelineMode = Contellation.Custom.Enums.Control.Scheduletimeline.Mode;

namespace Contellation.Custom.Controls
{
    // Thêm mới (viết lại Scheduletimeline cho mượt): tính vạch thước MỘT lần cho mỗi vùng nhìn, thước và lưới dùng chung.
    // Thay cho vòng lặp cũ trong RedrawGrid: (1) không tạo phần tử, chỉ ra danh sách toạ độ + nhãn;
    // (2) chỉ dùng Mode hợp lệ (Seconds..Year) – bản cũ rơi vào Mode.Minimum/Maximum → bước 0 → treo;
    // (3) bước vạch phụ theo lịch (AddMonths/AddYears...) chọn từ dãy "đẹp" (1,2,5,10,15,30...) để nhãn không chồng nhau.
    internal sealed class TimelineTicks
    {
        internal readonly struct Major
        {
            public Major(double x, double right, string label) { X = x; Right = right; Label = label; }
            public double X { get; }
            public double Right { get; }
            public string Label { get; }
        }

        internal readonly struct Minor
        {
            public Minor(double x, string label) { X = x; Label = label; }
            public double X { get; }
            public string Label { get; }
        }

        public DateTime Left { get; private set; }
        public DateTime Right { get; private set; }
        public double Width { get; private set; }
        public List<Major> Majors { get; } = new List<Major>();
        public List<Minor> Minors { get; } = new List<Minor>();

        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): StepSeconds → _stepSeconds, StepMinutes → _stepMinutes, StepHours → _stepHours, StepDays → _stepDays, StepMonths → _stepMonths, StepYears → _stepYears. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private static readonly int[] _stepSeconds = { 1, 2, 5, 10, 15, 30 };
        private static readonly int[] _stepMinutes = { 1, 2, 5, 10, 15, 30 };
        private static readonly int[] _stepHours = { 1, 2, 3, 6, 12 };
        private static readonly int[] _stepDays = { 1, 2, 5, 10, 15 };
        private static readonly int[] _stepMonths = { 1, 2, 3, 6 };
        private static readonly int[] _stepYears = { 1, 2, 5, 10, 20, 50, 100, 200, 500, 1000 };

        public static TimelineTicks Compute(Scheduletimeline owner, DateTime left, DateTime right, double width)
        {
            var result = new TimelineTicks { Left = left, Right = right, Width = width };
            long spanTicks = right.Ticks - left.Ticks;
            if (width <= 0 || spanTicks <= 0) return result;
            double pxPerTick = width / spanTicks;

            // Bề rộng chữ mẫu giống bản cũ ("yyyy.MM.dd HH:MM:SS" cho nhãn chính, "77" cho nhãn phụ).
            double majorTextW = owner.GetText("yyyy.MM.dd HH:MM:SS").WidthIncludingTrailingWhitespace + 8;
            double minorTextW = owner.GetText("77").WidthIncludingTrailingWhitespace + 10;

            // Chọn Mode chính như bản cũ (nhỏ hơn một bậc nếu đủ chỗ cho nhãn) nhưng kẹp trong [Seconds, Year].
            var near = TimeSpan.FromTicks(spanTicks).NearSpanMode();
            var less = ClampMode(near - 1);
            var more = ClampMode(near + 1);
            var major = UnitPx(less, pxPerTick) >= majorTextW ? less : UnitPx(near, pxPerTick) >= majorTextW ? near : more;
            int majorStep = 1;
            if (UnitPx(major, pxPerTick) < majorTextW) majorStep = PickStep(major, pxPerTick, majorTextW) ?? 1000;

            TimelineMode? minor = major > TimelineMode.Seconds ? major - 1 : null;
            int minorStep = 0;
            if (minor != null) minorStep = PickStep(minor.Value, pxPerTick, minorTextW) ?? 0;
            if (majorStep > 1) minorStep = 0; // đã phải gộp nhiều năm/nhãn chính → bỏ vạch phụ cho thoáng

            var current = AlignStart(left.GetMajorLeftEdge(major), major, majorStep);
            int guard = 0;
            while (current < right && guard++ < 5000)
            {
                var next = AddUnits(current, major, majorStep);
                if (next <= current) break;
                double x = (current.Ticks - left.Ticks) * pxPerTick;
                double xr = (next.Ticks - left.Ticks) * pxPerTick;
                result.Majors.Add(new Major(x, xr, current.ToFullString(major)));

                if (minor != null && minorStep > 0)
                {
                    var m = AddUnits(current, minor.Value, minorStep);
                    int g2 = 0;
                    while (m < next && g2++ < 5000)
                    {
                        if (m >= left)
                        {
                            double mx = (m.Ticks - left.Ticks) * pxPerTick;
                            if (mx > width) break;
                            result.Minors.Add(new Minor(mx, m.ToLastString(minor.Value)));
                        }
                        var mn = AddUnits(m, minor.Value, minorStep);
                        if (mn <= m) break;
                        m = mn;
                    }
                }
                current = next;
            }
            return result;
        }

        private static TimelineMode ClampMode(TimelineMode m)
            => m < TimelineMode.Seconds ? TimelineMode.Seconds : m > TimelineMode.Year ? TimelineMode.Year : m;

        // Độ dài xấp xỉ một đơn vị (đủ để chọn bước; vị trí vạch thật vẫn tính theo lịch).
        private static double UnitTicks(TimelineMode m) => m switch
        {
            TimelineMode.Seconds => TimeSpan.TicksPerSecond,
            TimelineMode.Minute => TimeSpan.TicksPerMinute,
            TimelineMode.Hour => TimeSpan.TicksPerHour,
            TimelineMode.Day => TimeSpan.TicksPerDay,
            TimelineMode.Month => TimeSpan.TicksPerDay * 30.44,
            _ => TimeSpan.TicksPerDay * 365.25,
        };

        private static double UnitPx(TimelineMode m, double pxPerTick) => UnitTicks(m) * pxPerTick;

        private static int? PickStep(TimelineMode m, double pxPerTick, double minPx)
        {
            var steps = m switch
            {
                TimelineMode.Seconds => _stepSeconds,
                TimelineMode.Minute => _stepMinutes,
                TimelineMode.Hour => _stepHours,
                TimelineMode.Day => _stepDays,
                TimelineMode.Month => _stepMonths,
                _ => _stepYears,
            };
            double unit = UnitPx(m, pxPerTick);
            foreach (var s in steps) if (unit * s >= minPx) return s;
            return null;
        }

        // Năm gộp nhiều bước (ví dụ 10 năm) → bắt đầu ở năm chia hết cho bước để nhãn tròn (2020, 2030...).
        private static DateTime AlignStart(DateTime start, TimelineMode m, int step)
        {
            if (step <= 1 || m != TimelineMode.Year) return start;
            int year = Math.Max(1, start.Year - start.Year % step);
            return new DateTime(year, 1, 1);
        }

        internal static DateTime AddUnits(DateTime t, TimelineMode m, int n)
        {
            try
            {
                return m switch
                {
                    TimelineMode.Seconds => t.AddSeconds(n),
                    TimelineMode.Minute => t.AddMinutes(n),
                    TimelineMode.Hour => t.AddHours(n),
                    TimelineMode.Day => t.AddDays(n),
                    TimelineMode.Month => t.AddMonths(n),
                    _ => t.AddYears(n),
                };
            }
            catch (ArgumentOutOfRangeException)
            {
                // Chạm giới hạn DateTime → dừng vòng lặp ở nơi gọi (next <= current).
                return t;
            }
        }
    }
}
