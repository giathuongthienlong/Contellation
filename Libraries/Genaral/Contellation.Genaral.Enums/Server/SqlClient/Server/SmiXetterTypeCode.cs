namespace Contellation.Genaral.Enums.Server
{
    internal enum SmiXetterTypeCode
    {
        XetBoolean,
        XetByte,
        XetBytes,
        XetChars,
        XetString,
        XetInt16,
        XetInt32,
        XetInt64,
        XetSingle,
        XetDouble,
        XetSqlDecimal,
        XetDateTime,
        XetGuid,
        GetVariantMetaData,     // no set call, just get
        GetXet,
        XetTime,                // XetTime mistakenly named, does not match getter/setter method name
        XetTimeSpan = XetTime,  // prefer using XetTimeSpan instead of XetTime.  Both mean the same thing for now.
        XetDateTimeOffset,
    }
}
