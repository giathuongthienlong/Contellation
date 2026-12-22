using Core.Data.Common.ConnectionString;
using Core.Data.SqlClient;
using Core.Data.SqlClient.Connection;
using System.Collections;
using System.ComponentModel;
using System.Data.Common;
using System.Globalization;
using System.Runtime.Serialization;
using System.Text;

namespace Contellation.General.Exceptions.Server
{
    [Serializable]
    public sealed partial class SqlException : System.Data.Common.DbException
    {
        private const string OriginalClientConnectionIdKey = "OriginalClientConnectionId";
        private const string RoutingDestinationKey = "RoutingDestination";
        private const int SqlExceptionHResult = unchecked((int)0x80131904);

        private readonly SqlErrorCollection _errors;
#if NETFRAMEWORK
        [OptionalField(VersionAdded = 4)]
#endif
        private Guid _clientConnectionId = Guid.Empty;
#if NETFRAMEWORK
        [IgnoreDataMember]
#endif
        private SqlBatchCommand _batchCommand;
#if NETFRAMEWORK
        [IgnoreDataMember]
#endif
        internal bool _doNotReconnect = false;
#if NETFRAMEWORK
        [IgnoreDataMember]
#endif
        [NonSerialized]
        private SqlConnectionEncryptionInfo _encryptionInfo;

        private SqlException(string message, SqlErrorCollection errorCollection, Exception innerException, Guid conId) : base(message, innerException)
        {
            HResult = SqlExceptionHResult;
            _errors = errorCollection;
            _clientConnectionId = conId;
        }
#if NET
        [System.Obsolete]
#endif
        private SqlException(SerializationInfo si, StreamingContext sc) : base(si, sc)
        {
            _errors = (SqlErrorCollection)si.GetValue("Errors", typeof(SqlErrorCollection));
            HResult = SqlExceptionHResult;
            foreach (SerializationEntry siEntry in si)
            {
                if (nameof(ClientConnectionId) == siEntry.Name)
                {
                    _clientConnectionId = (Guid)si.GetValue(nameof(ClientConnectionId), typeof(Guid));
                    break;
                }
            }
        }

        /// <inheritdoc cref="System.Exception.GetObjectData" />
#if NET
        [Obsolete("This API supports obsolete formatter-based serialization. It should not be called or extended by application code.", DiagnosticId = "SYSLIB0051", UrlFormat = "https://aka.ms/dotnet-warnings/{0}")]
#endif
        public override void GetObjectData(SerializationInfo si, StreamingContext context)
        {
            base.GetObjectData(si, context);
            si.AddValue("Errors", _errors, typeof(SqlErrorCollection));
            si.AddValue("ClientConnectionId", _clientConnectionId, typeof(object));

            // Writing sqlerrors to base exception data table
            for (int i = 0; i < Errors.Count; i++)
            {
                string key = "SqlError " + (i + 1);
                if (Data.Contains(key))
                {
                    Data.Remove(key);
                }
                Data.Add(key, Errors[i].ToString());
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public SqlErrorCollection Errors => _errors ?? new SqlErrorCollection();

        public Guid ClientConnectionId => _clientConnectionId;

        public byte Class => Errors.Count > 0 ? Errors[0].Class : default;

        public int LineNumber => Errors.Count > 0 ? Errors[0].LineNumber : default;

        public int Number => Errors.Count > 0 ? Errors[0].Number : default;

        public string Procedure => Errors.Count > 0 ? Errors[0].Procedure : default;

        public string Server => Errors.Count > 0 ? Errors[0].Server : default;

        public byte State => Errors.Count > 0 ? Errors[0].State : default;

        public override string Source => DbConnectionStringDefaults.ApplicationName;


#if NET
        protected override DbBatchCommand DbBatchCommand => BatchCommand;

        public new SqlBatchCommand BatchCommand
        {
            get => _batchCommand;
            internal set => _batchCommand = value;
        }
#else
        public SqlBatchCommand BatchCommand
        {
            get => _batchCommand;
            internal set => _batchCommand = value;
        }
#endif

        public SqlConnectionEncryptionInfo EncryptionInfo
        {
            get => _encryptionInfo ?? SqlConnectionEncryptionInfo.Empty;
            internal set => _encryptionInfo = value;
        }

        public override string ToString()
        {
            StringBuilder sb = new(base.ToString());
            sb.AppendLine();
            sb.AppendFormat(SQLMessage.ExClientConnectionId(), _clientConnectionId);

            if (Errors.Count > 0 && Number != 0)
            {
                sb.AppendLine();
                sb.AppendFormat(SQLMessage.ExErrorNumberStateClass(), Number, State, Class);
            }

            if (Data.Contains(OriginalClientConnectionIdKey))
            {
                sb.AppendLine();
                sb.AppendFormat(SQLMessage.ExOriginalClientConnectionId(), Data[OriginalClientConnectionIdKey]);
            }

            // If routed, provide the routing destination
            if (Data.Contains(RoutingDestinationKey))
            {
                sb.AppendLine();
                sb.AppendFormat(SQLMessage.ExRoutingDestination(), Data[RoutingDestinationKey]);
            }

            return sb.ToString();
        }

        internal static SqlException CreateException(
            SqlError error,
            string serverVersion,
            SqlConnectionInternal internalConnection,
            Exception innerException = null)
        {
            SqlErrorCollection errorCollection = new() { error };
            return CreateException(errorCollection, serverVersion, internalConnection, innerException);
        }

        internal static SqlException CreateException(SqlErrorCollection errorCollection, string serverVersion) =>
            CreateException(errorCollection, serverVersion, Guid.Empty, innerException: null, batchCommand: null);

        internal static SqlException CreateException(
            SqlErrorCollection errorCollection,
            string serverVersion,
            SqlBatchCommand batchCommand)
        {
            return CreateException(
                errorCollection,
                serverVersion,
                Guid.Empty,
                innerException: null,
                batchCommand: batchCommand);
        }

        internal static SqlException CreateException(
            SqlErrorCollection errorCollection,
            string serverVersion,
            SqlConnectionInternal internalConnection,
            Exception innerException = null)
        {
            return CreateException(
                errorCollection,
                serverVersion,
                internalConnection,
                innerException: innerException,
                batchCommand: null);
        }

        internal static SqlException CreateException(
            SqlErrorCollection errorCollection,
            string serverVersion,
            SqlConnectionInternal internalConnection,
            Exception innerException = null,
            SqlBatchCommand batchCommand = null)
        {
            Guid connectionId = (internalConnection == null) ? Guid.Empty : internalConnection._clientConnectionId;
            SqlException exception = CreateException(errorCollection, serverVersion, connectionId, innerException, batchCommand);

            if (internalConnection != null)
            {
                if ((internalConnection.OriginalClientConnectionId != Guid.Empty) && (internalConnection.OriginalClientConnectionId != internalConnection.ClientConnectionId))
                {
                    exception.Data.Add(OriginalClientConnectionIdKey, internalConnection.OriginalClientConnectionId);
                }

                if (!string.IsNullOrEmpty(internalConnection.RoutingDestination))
                {
                    exception.Data.Add(RoutingDestinationKey, internalConnection.RoutingDestination);
                }
            }

            return exception;
        }

        internal static SqlException CreateException(
            SqlErrorCollection errorCollection,
            string serverVersion,
            Guid conId,
            Exception innerException = null)
        {
            return CreateException(errorCollection, serverVersion, conId, innerException, batchCommand: null);
        }

        internal static SqlException CreateException(
            SqlErrorCollection errorCollection,
            string serverVersion,
            Guid conId,
            Exception innerException = null,
            SqlBatchCommand batchCommand = null)
        {
            StringBuilder message = new();
            for (int i = 0; i < errorCollection.Count; i++)
            {
                if (i > 0)
                {
                    message.Append(Environment.NewLine);
                }
                message.Append(errorCollection[i].Message);
            }

            if (innerException is null &&
                errorCollection is not null &&
                errorCollection.Count > 0 &&
                errorCollection[0].Win32ErrorCode != 0 &&
                errorCollection[0].Win32ErrorCode != -1)
            {
                innerException = new Win32Exception(errorCollection[0].Win32ErrorCode);
            }

            SqlException exception = new(message.ToString(), errorCollection, innerException, conId);
            exception.BatchCommand = batchCommand;
            exception.Data.Add("HelpLink.ProdName", "Microsoft SQL Server");
            if (!string.IsNullOrEmpty(serverVersion))
            {
                exception.Data.Add("HelpLink.ProdVer", serverVersion);
            }
            exception.Data.Add("HelpLink.EvtSrc", "MSSQLServer");
            if (errorCollection is not null && errorCollection.Count > 0)
            {
                exception.Data.Add("HelpLink.EvtID", errorCollection[0].Number.ToString(CultureInfo.InvariantCulture));
            }
            exception.Data.Add("HelpLink.BaseHelpUrl", "https://go.microsoft.com/fwlink");
            exception.Data.Add("HelpLink.LinkId", "20476");

            return exception;
        }

        internal SqlException InternalClone()
        {
            SqlException exception = new(Message, _errors, InnerException, _clientConnectionId);
            if (Data != null)
            {
                foreach (DictionaryEntry entry in Data)
                {
                    exception.Data.Add(entry.Key, entry.Value);
                }
            }
            exception._batchCommand = _batchCommand;
            exception._doNotReconnect = _doNotReconnect;
            exception._encryptionInfo = _encryptionInfo;
            return exception;
        }
    }
}
