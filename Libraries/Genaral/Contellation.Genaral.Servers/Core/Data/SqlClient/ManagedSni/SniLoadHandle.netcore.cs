
#if NET
using Contellation.Genaral.Enums.Server;
using Core.Data.SqlClient.Parser;

namespace Core.Data.SqlClient.ManagedSni
{
    internal static class SniLoadHandle
    {
        [ThreadStatic]
        private static SniError? s_lastError;

        public static SniError LastError
        {
            get
            {
                return s_lastError ??= SniError.Success;
            }

            set
            {
                s_lastError = value;
            }
        }

        public const uint Status = TdsEnums.SNI_SUCCESS;

        public const EncryptionOptions Options = EncryptionOptions.OFF;

        public const bool ClientOSEncryptionSupport = true;
    }
}

#endif