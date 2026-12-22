namespace Contellation.General.Extensions.Server
{
    internal static class AuthenticationFeatureSwitches
    {
        #region Feature Switches

        [FeatureSwitchDefinition("Switch.Microsoft.Data.SqlClient.EnableAppConfig")]
        internal static bool EnableAppConfig =>
            AcquireAndReturn(
                "Switch.Microsoft.Data.SqlClient.EnableAppConfig",
                ref s_enableAppConfig,
                defaultValue: true);

        [FeatureSwitchDefinition("Switch.Microsoft.Data.SqlClient.EnableAzureExtensionDiscovery")]
        internal static bool EnableAzureExtensionDiscovery =>
            AcquireAndReturn(
                "Switch.Microsoft.Data.SqlClient.EnableAzureExtensionDiscovery",
                ref s_enableAzureExtensionDiscovery,
                defaultValue: true);

        #endregion

        #region Helpers

        // The possible states of a feature switch.
        internal enum SwitchValue : byte
        {
            None = 0,
            True = 1,
            False = 2
        }

        internal static SwitchValue s_enableAppConfig;
        internal static SwitchValue s_enableAzureExtensionDiscovery;

        private static bool AcquireAndReturn(
            string switchName, ref SwitchValue switchValue, bool defaultValue)
        {
            // Short circuit if we've already cached the switch value.
            if (switchValue != SwitchValue.None)
            {
                return switchValue == SwitchValue.True;
            }

            // Acquire the switch value from AppContext.  If not present, use the default value.
            bool enabled =
                AppContext.TryGetSwitch(switchName, out bool acquiredValue) ? acquiredValue : defaultValue;

            switchValue = enabled ? SwitchValue.True : SwitchValue.False;
            return enabled;
        }
        #endregion
    }
}
