namespace Contellation.Custom.Extensions
{
    public static class DateTimeExtensions
    {
        public static long GetTimestamp(this DateTime dateTime)
        {
            return (long)dateTime.Subtract(new DateTime(1970, 1, 1)).TotalSeconds;
        }

        public static long GetMillisTimestamp(this DateTime dateTime)
        {
            // Should be 10^-3
            return (long)dateTime.Subtract(new DateTime(1970, 1, 1)).TotalMilliseconds;
        }

        public static long GetMicroTimestamp(this DateTime dateTime)
        {
            // Should be 10^-6
            return (long)dateTime.Subtract(new DateTime(1970, 1, 1)).Ticks
                / (TimeSpan.TicksPerMillisecond / 1000);
        }
    }
}
