using Core.Data.SqlClient.Server;
using System.Data.SqlTypes;

namespace Contellation.General.Interfaces.Server
{
    internal interface In_TypedGettersV3
    {
        bool IsDBNull(int ordinal);

        SmiMetaData GetVariantType(int ordinal);

        bool GetBoolean(int ordinal);

        byte GetByte(int ordinal);

        long GetBytesLength(int ordinal);
        int GetBytes(int ordinal, long fieldOffset, byte[] buffer, int bufferOffset, int length);

        long GetCharsLength(int ordinal);
        int GetChars(int ordinal, long fieldOffset, char[] buffer, int bufferOffset, int length);
        string GetString(int ordinal);

        short GetInt16(int ordinal);

        int GetInt32(int ordinal);

        long GetInt64(int ordinal);

        float GetSingle(int ordinal);

        double GetDouble(int ordinal);

        SqlDecimal GetSqlDecimal(int ordinal);

        DateTime GetDateTime(int ordinal);

        Guid GetGuid(int ordinal);
        TimeSpan GetTimeSpan(int ordinal);
        DateTimeOffset GetDateTimeOffset(int ordinal);
    }
}
