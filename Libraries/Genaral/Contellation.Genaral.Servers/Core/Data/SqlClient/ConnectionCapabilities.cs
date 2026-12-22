using Core.Data.SqlClient.Parser;

namespace Core.Data.SqlClient
{
    internal sealed class ConnectionCapabilities
    {
        public uint TdsVersion { get; set; }

        public byte ServerMajorVersion { get; set; }

        public byte ServerMinorVersion { get; set; }

        public ushort ServerBuildNumber { get; set; }

        public string ServerVersion =>
            $"{ServerMajorVersion:00}.{ServerMinorVersion:00}.{ServerBuildNumber:0000}";

        public bool Is2012OrNewer =>
            TdsVersion is TdsEnums.TDS7X_VERSION or TdsEnums.TDS80_VERSION;

        public bool IsAzureSql { get; set; }

        public bool TraceHeader => Is2012OrNewer;

        public bool Utf8 { get; set; }

        public bool DnsCaching { get; set; }

        public byte DataClassificationVersion { get; set; }

        public bool GlobalTransactionsAvailable { get; set; }

        public bool GlobalTransactionsSupported { get; set; }

        public bool EnhancedRouting { get; set; }

        public bool ReadOnlyFailoverPartnerConnection { get; set; }

        public byte VectorVersion { get; set; }

        public bool JsonType { get; set; }

        public byte ColumnEncryptionVersion { get; set; }

        public string? ColumnEncryptionEnclaveType { get; set; }

        public void Reset()
        {
            TdsVersion = 0;
            ServerMajorVersion = 0;
            ServerMinorVersion = 0;
            ServerBuildNumber = 0;

            IsAzureSql = false;
            Utf8 = false;
            DnsCaching = false;
            DataClassificationVersion = TdsEnums.DATA_CLASSIFICATION_NOT_ENABLED;
            GlobalTransactionsAvailable = false;
            GlobalTransactionsSupported = false;
            EnhancedRouting = false;
            ReadOnlyFailoverPartnerConnection = false;
            VectorVersion = TdsEnums.VECTOR_VERSION_NOT_SUPPORTED;
            JsonType = false;
            ColumnEncryptionVersion = TdsEnums.TCE_NOT_ENABLED;
            ColumnEncryptionEnclaveType = null;
        }
    }
}
