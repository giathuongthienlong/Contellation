#if NETFRAMEWORK

using System.Configuration;

namespace Core.Data.SqlClient.LocalDb
{
    internal sealed class LocalDbInstanceElement : ConfigurationElement
    {
        [ConfigurationProperty("name", IsRequired = true)]
        public string Name => this["name"] as string;

        [ConfigurationProperty("version", IsRequired = true)]
        public string Version => this["version"] as string;
    }
}

#endif