namespace Core.Data.Common
{
    internal static class Float16Converter
    {
        private const int Binary16MantissaBits = 10;
        private const int Binary16ExponentBias = 15;
        private const int Binary16MaxExponent = 0x1F;

        private const int Binary32MantissaBits = 23;
        private const int Binary32ExponentBias = 127;
        private const int Binary32MaxExponent = 0xFF;

        private const int MantissaShift = Binary32MantissaBits - Binary16MantissaBits;

        private const int Binary32QuietBit = 1 << (Binary32MantissaBits - 1);

        internal static float ToSingle(ushort bits)
        {
#if NET
            return (float)BitConverter.UInt16BitsToHalf(bits);
#else
            return ManualToSingle(bits);
#endif
        }

        internal static float ManualToSingle(ushort bits)
        {
            int sign = (bits >> 15) & 0x1;
            int exponent = (bits >> Binary16MantissaBits) & Binary16MaxExponent;
            int mantissa = bits & 0x3FF;

            if (exponent == Binary16MaxExponent)
            {
                return mantissa == 0
                    ? Int32BitsToSingle((sign << 31) | (Binary32MaxExponent << Binary32MantissaBits))
                    : Int32BitsToSingle(
                        (sign << 31) |
                        (Binary32MaxExponent << Binary32MantissaBits) |
                        Binary32QuietBit |
                        (mantissa << MantissaShift));
            }

            if (exponent == 0)
            {
                if (mantissa == 0)
                {
                    return Int32BitsToSingle(sign << 31);
                }

                do
                {
                    mantissa <<= 1;
                    exponent--;
                }
                while ((mantissa & 0x400) == 0);

                mantissa &= 0x3FF;
                exponent++;
            }

            int rebiasedExponent = exponent - Binary16ExponentBias + Binary32ExponentBias;

            return Int32BitsToSingle(
                (sign << 31) |
                (rebiasedExponent << Binary32MantissaBits) |
                (mantissa << MantissaShift));
        }

        private static float Int32BitsToSingle(int value)
        {
#if NET
            return BitConverter.Int32BitsToSingle(value);
#else
            return BitConverterCompatible.Int32BitsToSingle(value);
#endif
        }
    }
}
