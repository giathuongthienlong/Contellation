#if NETFRAMEWORK

using System.Configuration;

namespace Core.Data.SqlClient.LocalDb
{
    internal sealed class LocalDbConfigurationSection : ConfigurationSection
    {
        [ConfigurationProperty("localdbinstances", IsRequired = true)]
        public LocalDbInstancesCollection LocalDbInstances =>
            (LocalDbInstancesCollection)this["localdbinstances"] ?? new LocalDbInstancesCollection();
    }
}

#endif