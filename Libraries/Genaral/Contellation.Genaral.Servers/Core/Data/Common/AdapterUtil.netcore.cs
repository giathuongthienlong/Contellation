#if NET

namespace Core.Data.Common
{
    internal static partial class ADP
    {
        // ConnectionUtil
        internal static Exception IncorrectPhysicalConnectionType() =>
            new ArgumentException(StringsHelper.GetString(Strings.SNI_IncorrectPhysicalConnectionType));
    }
}

#endif
