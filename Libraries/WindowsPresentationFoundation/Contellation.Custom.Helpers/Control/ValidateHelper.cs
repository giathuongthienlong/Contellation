namespace Contellation.Custom.Helpers.Control
{
    public class ValidateHelper
    {
        public static bool IsInRangeOfDouble(object value)
        {
            var v = (double)value;
            return !(double.IsNaN(v) || double.IsInfinity(v));
        }

        public static bool IsInRangeOfPosDouble(object value)
        {
            var v = (double)value;
            return !(double.IsNaN(v) || double.IsInfinity(v)) && v > 0;
        }

        public static bool IsInRangeOfPosDoubleIncludeZero(object value)
        {
            var v = (double)value;
            return !(double.IsNaN(v) || double.IsInfinity(v)) && v >= 0;
        }

        public static bool IsInRangeOfNegDouble(object value)
        {
            var v = (double)value;
            return !(double.IsNaN(v) || double.IsInfinity(v)) && v < 0;
        }

        public static bool IsInRangeOfNegDoubleIncludeZero(object value)
        {
            var v = (double)value;
            return !(double.IsNaN(v) || double.IsInfinity(v)) && v <= 0;
        }

        public static bool IsInRangeOfPosInt(object value)
        {
            var v = (int)value;
            return v > 0;
        }

        public static bool IsInRangeOfPosIntIncludeZero(object value)
        {
            var v = (int)value;
            return v >= 0;
        }

        public static bool IsInRangeOfNegInt(object value)
        {
            var v = (int)value;
            return v < 0;
        }

        public static bool IsInRangeOfNegIntIncludeZero(object value)
        {
            var v = (int)value;
            return v <= 0;
        }
    }
}
