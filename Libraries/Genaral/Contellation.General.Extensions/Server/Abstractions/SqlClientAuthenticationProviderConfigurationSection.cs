using System.ComponentModel;
using System.Configuration;

namespace Contellation.General.Extensions.Server
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    public sealed class SqlClientAuthenticationProviderConfigurationSection : ConfigurationSection
    {
        public const string Name = "SqlClientAuthenticationProviders";

        [ConfigurationProperty("providers")]
        public ProviderSettingsCollection Providers => (ProviderSettingsCollection)this["providers"];

        [ConfigurationProperty("initializerType")]
        public string InitializerType => this["initializerType"] as string ?? string.Empty;

        [ConfigurationProperty("applicationClientId", IsRequired = false)]
        public string ApplicationClientId => this["applicationClientId"] as string ?? string.Empty;

        [ConfigurationProperty("useWamBroker", IsRequired = false)]
        public string UseWamBroker => this["useWamBroker"] as string ?? string.Empty;
    }
}
