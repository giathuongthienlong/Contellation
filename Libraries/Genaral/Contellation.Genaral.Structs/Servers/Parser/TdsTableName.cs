using Contellation.Genaral.Servers.Data.Common;

namespace Contellation.Genaral.Structs.Servers.Parser
{
    internal struct TdsTableName
    {
        private string _multipartName;
        private string _serverName;
        private string _catalogName;
        private string _schemaName;
        private string _tableName;

        internal TdsTableName(string[] parts)
        {
            _multipartName = null;
            _serverName = parts[0];
            _catalogName = parts[1];
            _schemaName = parts[2];
            _tableName = parts[3];
        }

        internal TdsTableName(string multipartName)
        {
            // @TODO: Is it faster to just parse this now versus rather than check everytime the parts are accessed?
            _multipartName = multipartName;
            _serverName = null;
            _catalogName = null;
            _schemaName = null;
            _tableName = null;
        }

        internal string ServerName
        {
            get
            {
                ParseMultipartName();
                return _serverName;
            }
            set { _serverName = value; }
        }

        internal string CatalogName
        {
            get
            {
                ParseMultipartName();
                return _catalogName;
            }
            set { _catalogName = value; }
        }

        internal string SchemaName
        {
            get
            {
                ParseMultipartName();
                return _schemaName;
            }
            set { _schemaName = value; }
        }

        internal string TableName
        {
            get
            {
                ParseMultipartName();
                return _tableName;
            }
            set { _tableName = value; }
        }

        private void ParseMultipartName()
        {
            if (_multipartName != null)
            {
                string[] parts = MultipartIdentifier.ParseMultipartIdentifier(
                    _multipartName,
                    Strings.SQL_TDSParserTableName,
                    throwOnEmptyMultipartIdentifier: false);

                _serverName = parts[0];
                _catalogName = parts[1];
                _schemaName = parts[2];
                _tableName = parts[3];
                _multipartName = null;
            }
        }
    }
}
