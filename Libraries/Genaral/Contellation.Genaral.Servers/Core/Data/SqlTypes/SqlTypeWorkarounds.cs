using Contellation.General.Event.Server;
using Core.Data.SqlClient;
using System.Data.SqlTypes;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Xml;

namespace Core.Data.SqlTypes
{
    internal static class SqlTypeWorkarounds
    {
        #region Work around inability to access SqlXml.CreateSqlXmlReader

        private static readonly XmlReaderSettings s_defaultXmlReaderSettings = new() { ConformanceLevel = ConformanceLevel.Fragment };
        private static readonly XmlReaderSettings s_defaultXmlReaderSettingsCloseInput = new() { ConformanceLevel = ConformanceLevel.Fragment, CloseInput = true };
        private static readonly XmlReaderSettings s_defaultXmlReaderSettingsAsyncCloseInput = new() { Async = true, ConformanceLevel = ConformanceLevel.Fragment, CloseInput = true };

        private static readonly XmlParserContext s_defaultXmlParserContext = new(
            nt: null, nsMgr: null, xmlLang: string.Empty, xmlSpace: XmlSpace.None,
            Encoding.Unicode);

        internal const SqlCompareOptions SqlStringValidSqlCompareOptionMask =
            SqlCompareOptions.BinarySort |
            SqlCompareOptions.BinarySort2 |
            SqlCompareOptions.IgnoreCase |
            SqlCompareOptions.IgnoreWidth |
            SqlCompareOptions.IgnoreNonSpace |
            SqlCompareOptions.IgnoreKanaType;

        internal static XmlReader SqlXmlCreateSqlXmlReader(Stream stream, bool closeInput, bool async)
        {
            Debug.Assert(closeInput || !async, "Currently we do not have pre-created settings for !closeInput+async");

            XmlReaderSettings settingsToUse = closeInput
                ? async
                    ? s_defaultXmlReaderSettingsAsyncCloseInput
                    : s_defaultXmlReaderSettingsCloseInput
                : s_defaultXmlReaderSettings;

            return XmlReader.Create(stream, settingsToUse, s_defaultXmlParserContext);
        }

        #endregion

        #region Work around inability to access SqlDateTime.ToDateTime
        internal static DateTime SqlDateTimeToDateTime(int daypart, int timepart)
        {
            const double SQLTicksPerMillisecond = 0.3;
            const int SQLTicksPerSecond = 300;
            const int SQLTicksPerMinute = SQLTicksPerSecond * 60;
            const int SQLTicksPerHour = SQLTicksPerMinute * 60;
            const int SQLTicksPerDay = SQLTicksPerHour * 24;
            const uint MinDayOffset = 53690;
            const uint MaxDay = 2958463;
            const uint MaxTime = SQLTicksPerDay - 1;
            const long BaseDateTicks = 599266080000000000L;

            if ((uint)(daypart + MinDayOffset) > (MaxDay + MinDayOffset) || (uint)timepart > MaxTime)
            {
                ThrowOverflowException();
            }

            long dayticks = daypart * TimeSpan.TicksPerDay;
            double timePartPerMs = timepart / SQLTicksPerMillisecond;
            timePartPerMs += 0.5;
            long timeTicks = ((long)timePartPerMs) * TimeSpan.TicksPerMillisecond;
            long totalTicks = BaseDateTicks + dayticks + timeTicks;
            return new DateTime(totalTicks);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static Exception ThrowOverflowException() => throw SQL.DateTimeOverflow();

        #endregion

#if NETFRAMEWORK

        #region Work around inability to access `new SqlBinary(byte[], bool)`

        private static readonly Func<byte[], SqlBinary> ByteArrayToSqlBinaryFactory =
            CreateFactory<SqlBinary, byte[], bool>(value => new SqlBinary(value));

        internal static SqlBinary ByteArrayToSqlBinary(byte[] value) =>
            ByteArrayToSqlBinaryFactory(value);

        #endregion

        #region Work around SqlDecimal.WriteTdsValue not existing in netfx

        internal static void SqlDecimalWriteTdsValue(SqlDecimal value, Span<uint> outSpan)
        {
            Debug.Assert(outSpan.Length == 4, "Output span must be 4 elements long.");

            int[] data = value.Data;
            outSpan[0] = (uint)data[0];
            outSpan[1] = (uint)data[1];
            outSpan[2] = (uint)data[2];
            outSpan[3] = (uint)data[3];
        }

        #endregion

        #region Work around inability to access `new SqlGuid(byte[], bool)`

        private static readonly Func<byte[], SqlGuid> ByteArrayToSqlGuidFactory =
            CreateFactory<SqlGuid, byte[], bool>(value => new SqlGuid(value));

        internal static SqlGuid ByteArrayToSqlGuid(byte[] value) =>
            ByteArrayToSqlGuidFactory(value);

        #endregion

        #region Work around inability to access `new SqlMoney(long, int)` and `SqlMoney.ToInternalRepresentation()`

        private static readonly Func<long, SqlMoney> LongToSqlMoneyFactory =
            CreateFactory<SqlMoney, long, int>(value => new SqlMoney((decimal)value / 10000));

        private delegate long SqlMoneyToLongDelegate(ref SqlMoney @this);
        private static readonly SqlMoneyToLongDelegate SqlMoneyToLongFactory =
            CreateSqlMoneyToLongFactory();

        internal static SqlMoney LongToSqlMoney(long value) =>
            LongToSqlMoneyFactory(value);

        internal static long SqlMoneyToLong(SqlMoney value) =>
            SqlMoneyToLongFactory(ref value);

        private static SqlMoneyToLongDelegate CreateSqlMoneyToLongFactory()
        {
            try
            {
                MethodInfo method = typeof(SqlMoney).GetMethod(
                    "ToSqlInternalRepresentation",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.ExactBinding,
                    binder: null,
                    types: Array.Empty<Type>(),
                    modifiers: null);

                if (method is not null && method.ReturnType == typeof(long))
                {
                    _ = method.Invoke(SqlMoney.Zero, Array.Empty<object>());

                    var del = (SqlMoneyToLongDelegate)method.CreateDelegate(typeof(SqlMoneyToLongDelegate), target: null);

                    return del;
                }
            }
            catch
            {
            }

            SqlClientEventSource.Log.TryTraceEvent("SqlTypeWorkarounds.CreateSqlMoneyToLongFactory | Info | SqlMoney.ToInternalRepresentation(SqlMoney) not found. Less efficient fallback method will be used.");
            return (ref SqlMoney value) => value.IsNull ? 0 : (long)(value.ToDecimal() * 10000);
        }

        #endregion

        private static unsafe Func<TValue, TInstance> CreateFactory<TInstance, TValue, TIgnored>(
            Func<TValue, TInstance> fallbackFactory)
            where TInstance : struct
        {
            try
            {
                // Look for TInstance constructor that takes TValue, TIgnored
                ConstructorInfo ctor = typeof(TInstance).GetConstructor(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    binder: null,
                    types: new[] { typeof(TValue), typeof(TIgnored) },
                    modifiers: null);

                if (ctor is not null)
                {
                    IntPtr fnPtr;

                    TInstance FastFactory(TValue value)
                    {
                        TInstance result = default;
                        ((delegate* managed<ref TInstance, TValue, TIgnored, void>)fnPtr)(
                            ref result,
                            value,
                            default);
                        return result;
                    }

                    static void DummyNoOp(ref TInstance @this, TValue value, TIgnored ignored) { }
                    fnPtr = (IntPtr)(delegate* managed<ref TInstance, TValue, TIgnored, void>)(&DummyNoOp);
                    FastFactory(default);

                    fnPtr = ctor.MethodHandle.GetFunctionPointer();
                    return FastFactory;
                }
            }
            catch
            {
            }

            SqlClientEventSource.Log.TryTraceEvent("SqlTypeWorkarounds.CreateFactory | Info | {0}..ctor({1}, {2}) not found. Less efficient fallback method will be used.", typeof(TInstance).Name, typeof(TValue).Name, typeof(TIgnored).Name);
            return fallbackFactory;
        }

#endif
    }
}
