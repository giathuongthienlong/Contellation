using Contellation.Genaral.Enums.Server;

namespace Core.Data.SqlClient
{
    public class SqlNotificationEventArgs : EventArgs
    {
        private readonly SqlNotificationType _type;
        private readonly SqlNotificationInfo _info;
        private readonly SqlNotificationSource _source;

        public SqlNotificationEventArgs(SqlNotificationType type, SqlNotificationInfo info, SqlNotificationSource source)
        {
            _info = info;
            _source = source;
            _type = type;
        }

        public SqlNotificationType Type => _type;

        public SqlNotificationInfo Info => _info;

        public SqlNotificationSource Source => _source;
    }
}
