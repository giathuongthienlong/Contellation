using Core.Data.SqlClient.Server;
using System.Data.SqlTypes;

namespace Contellation.General.Interfaces.Server
{
    internal interface In_TypedSettersV3
    {
        void SetVariantMetaData(int ordinal, SmiMetaData metaData);

        void SetDBNull(int ordinal);

        void SetBoolean(int ordinal, bool value);

        void SetByte(int ordinal, byte value);

        int SetBytes(int ordinal, long fieldOffset, byte[] buffer, int bufferOffset, int length);
        void SetBytesLength(int ordinal, long length);

        int SetChars(int ordinal, long fieldOffset, char[] buffer, int bufferOffset, int length);
        void SetCharsLength(int ordinal, long length);

        void SetString(int ordinal, string value, int offset, int length);

        void SetInt16(int ordinal, short value);

        void SetInt32(int ordinal, int value);

        void SetInt64(int ordinal, long value);

        void SetSingle(int ordinal, float value);

        void SetDouble(int ordinal, double value);

        // valid for SqlDbType.Numeric (uses SqlDecimal since Decimal cannot hold full range)
        void SetSqlDecimal(int ordinal, SqlDecimal value);

        void SetDateTime(int ordinal, DateTime value);

        void SetGuid(int ordinal, Guid value);
        void SetTimeSpan(int ordinal, TimeSpan value);
        void SetDateTimeOffset(int ordinal, DateTimeOffset value);
    }
}
