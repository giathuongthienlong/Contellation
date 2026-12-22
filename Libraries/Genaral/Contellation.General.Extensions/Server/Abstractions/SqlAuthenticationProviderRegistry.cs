using Contellation.Genaral.Enums.Server;
using Contellation.General.Event.Server;
using Core.Data.SqlClient;
using System.Configuration;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace Contellation.General.Extensions.Server
{
    internal sealed class SqlAuthenticationProviderRegistry
    {
        #region Private Fields

        private readonly object _sync = new();

        private bool _bootstrapInProgress;

        private int _initializerThreadId;

        private bool IsInvokingConfiguredInitializer =>
            Volatile.Read(ref _initializerThreadId) == Environment.CurrentManagedThreadId;

        private bool _bootstrapCompleted;

        private ExceptionDispatchInfo? _bootstrapFailure;

        private readonly Dictionary<SqlAuthenticationMethod, ExceptionDispatchInfo>
            _configurationFailures = new();

        private ExceptionDispatchInfo? _initializerFailure;

        private static readonly SqlAuthenticationProviderRegistry Instance = new();

        private readonly Dictionary<SqlAuthenticationMethod, ProviderRegistration> _providers = new();

        internal enum RegistrationTier
        {
            Default,
            Application,
            Config
        }

        private sealed class ProviderRegistration(SqlAuthenticationProvider provider, RegistrationTier tier)
        {
            internal SqlAuthenticationProvider Provider { get; } = provider;
            internal RegistrationTier Tier { get; } = tier;
        }

        private SqlAuthenticationConfiguration _configuration = new();

        #endregion

        #region Internal Methods

        internal static SqlAuthenticationProvider? GetProvider(
            SqlAuthenticationMethod authenticationMethod)
        {
            try
            {
                Instance.EnsureBootstrapped();
            }
            catch (Exception e) when (ExceptionHelpers.IsRecoverableException(e))
            {
                SqlClientEventSource.Log.TryTraceEvent(
                    "SqlAuthenticationProvider.GetProvider bootstrap failed for {0}; checking " +
                    "registered providers. Check " +
                    "app.config provider and initializer type names, public parameterless " +
                    "constructors, initializer implementations and supported authentication " +
                    "methods. Upgrade all SqlClient family packages together to the same " +
                    "version. Bootstrap failures are cached; register an application provider " +
                    "with SetProvider, or correct the cause and restart the application. Error: {1}",
                    authenticationMethod, e);
            }
            ExceptionDispatchInfo? configurationFailure;
            lock (Instance._sync)
            {
                Instance._configurationFailures.TryGetValue(authenticationMethod,
                    out configurationFailure);
                Instance._providers.TryGetValue(authenticationMethod, out ProviderRegistration? value);
                if (configurationFailure is null &&
                    value is not null &&
                    (Instance._initializerFailure is null || value.Tier != RegistrationTier.Default))
                {
                    return value.Provider;
                }
                configurationFailure ??= Instance._initializerFailure;
            }
            if (configurationFailure is not null)
            {
                SqlClientEventSource.Log.TryTraceEvent(
                    "Authentication configuration failed for {0}; no fallback provider will be " +
                    "used. Register a provider explicitly or correct configuration and restart. " +
                    "Error: {1}", authenticationMethod, configurationFailure.SourceException);
            }
            return null;
        }

        internal static bool SetProvider(
            SqlAuthenticationMethod authenticationMethod,
            SqlAuthenticationProvider provider)
        {
            try
            {
                try
                {
                    Instance.EnsureBootstrapped();
                }
                catch (Exception e)
                when (!Instance.IsInvokingConfiguredInitializer &&
                      ExceptionHelpers.IsRecoverableException(e))
                {
                    SqlClientEventSource.Log.TryTraceEvent(
                        "SqlAuthenticationProvider.SetProvider bootstrap failed for {0}; continuing " +
                        "with application registration. Bootstrap will not be retried; existing " +
                        "configuration registrations retain precedence. Error: {1}",
                        authenticationMethod, e);
                }
                if (provider is null)
                {
                    throw new ArgumentNullException(nameof(provider));
                }
                return Instance.Register(authenticationMethod, provider);
            }
            catch (Exception e)
            when (!Instance.IsInvokingConfiguredInitializer &&
                  ExceptionHelpers.IsRecoverableException(e))
            {
                SqlClientEventSource.Log.TryTraceEvent(
                    "SqlAuthenticationProvider.SetProvider failed for {0}; returning false. Pass a " +
                    "non-null provider that supports this method and fix any throwing IsSupported, " +
                    "BeforeLoad or BeforeUnload callbacks. Error: {1}",
                    authenticationMethod, e);
                return false;
            }
        }

        [RequiresUnreferencedCode("Azure extension discovery loads types and constructors by name.")]
        [RequiresDynamicCode("Azure extension discovery constructs providers dynamically.")]
        internal void LoadAzureExtension(Func<Assembly?> loadAssembly)
        {
            try
            {
                Assembly? assembly = loadAssembly();
                if (assembly is null)
                {
                    SqlClientEventSource.Log.TryTraceEvent(
                        nameof(SqlAuthenticationProviderRegistry) +
                        ": Azure extension assembly={0} not found; no default Active Directory " +
                        "provider installed",
                        AzureExtensionLoader.AssemblyName);
                    return;
                }

                SqlClientEventSource.Log.TryTraceEvent(
                    nameof(SqlAuthenticationProviderRegistry) +
                    ": Azure extension assembly={0} found; attempting to set as default provider for " +
                    "all Active Directory authentication methods",
                    assembly.GetName());

                // Resolve by name to keep the Azure extension optional, without a static dependency.
                const string className =
                    "Core.Data.SqlClient.ActiveDirectoryAuthenticationProvider";
                Type? type = assembly.GetType(className);

                if (type is null)
                {
                    SqlClientEventSource.Log.TryTraceEvent(
                        nameof(SqlAuthenticationProviderRegistry) +
                        ": Azure extension does not contain class={0}; no default Active Directory " +
                        "provider installed",
                        className);

                    return;
                }

                // Require the modern options contract rather than probing older constructors or types.
                const string optionsTypeName =
                    "Microsoft.Data.SqlClient.ActiveDirectoryAuthenticationProviderOptions";
                Type optionsType = assembly.GetType(optionsTypeName)
                    ?? throw new TypeLoadException(
                        $"Azure authentication discovery requires '{optionsTypeName}'. Upgrade the " +
                        "'Microsoft.Data.SqlClient.Extensions.Azure' package to version 7.0.2 or " +
                        "later with the options-based provider contract, and keep SqlClient family " +
                        "package versions compatible.");

                SqlAuthenticationProvider? instance = CreateAzureAuthenticationProvider(
                    type,
                    optionsType,
                    _configuration.ApplicationClientId,
                    _configuration.UseWamBroker);

                if (instance is null)
                {
                    SqlClientEventSource.Log.TryTraceEvent(
                        nameof(SqlAuthenticationProviderRegistry) +
                        ": Failed to instantiate Azure extension class={0}; no default Active " +
                        "Directory provider installed",
                        className);

                    return;
                }

                // Share one provider across methods, filling only unregistered methods at Default tier.
                Register(SqlAuthenticationMethod.ActiveDirectoryIntegrated, instance, RegistrationTier.Default);
#pragma warning disable 0618 // Type or member is obsolete
                Register(SqlAuthenticationMethod.ActiveDirectoryPassword, instance, RegistrationTier.Default);
#pragma warning restore 0618 // Type or member is obsolete
                Register(SqlAuthenticationMethod.ActiveDirectoryInteractive, instance, RegistrationTier.Default);
                Register(SqlAuthenticationMethod.ActiveDirectoryServicePrincipal, instance, RegistrationTier.Default);
                Register(SqlAuthenticationMethod.ActiveDirectoryDeviceCodeFlow, instance, RegistrationTier.Default);
                Register(SqlAuthenticationMethod.ActiveDirectoryManagedIdentity, instance, RegistrationTier.Default);
                Register(SqlAuthenticationMethod.ActiveDirectoryMSI, instance, RegistrationTier.Default);
                Register(SqlAuthenticationMethod.ActiveDirectoryDefault, instance, RegistrationTier.Default);
                Register(SqlAuthenticationMethod.ActiveDirectoryWorkloadIdentity, instance, RegistrationTier.Default);

                SqlClientEventSource.Log.TryTraceEvent(
                    nameof(SqlAuthenticationProviderRegistry) +
                    ": Attempted to register Azure extension class={0} as the default for Active " +
                    "Directory authentication methods; existing registrations were preserved",
                    className);
            }
            catch (Exception ex) when (ExceptionHelpers.IsRecoverableException(ex))
            {
                // Optional discovery failures must not poison bootstrap or block explicit registration.
                SqlClientEventSource.Log.TryTraceEvent(
                    nameof(SqlAuthenticationProviderRegistry) +
                    ": Azure extension assembly={0} not found or not usable; default registration " +
                    "did not complete. Error: {1}",
                    AzureExtensionLoader.AssemblyName,
                    ex);
            }
        }

        [RequiresUnreferencedCode("Azure provider constructors and properties are discovered by name.")]
        [RequiresDynamicCode("Azure providers are constructed dynamically.")]
        internal static SqlAuthenticationProvider? CreateAzureAuthenticationProvider(
            Type providerType,
            Type optionsType,
            string? applicationClientId,
            bool? useWamBroker)
        {
            // Require the options constructor even when there are no configured overrides.
            ConstructorInfo optionsCtor = providerType.GetConstructor([optionsType])
                ?? throw new MissingMethodException(
                    providerType.FullName, $".ctor({optionsType.FullName})");
            // Start with the extension's defaults and change only explicitly configured options.
            object? options = Activator.CreateInstance(optionsType);

            if (applicationClientId is not null)
            {
                PropertyInfo applicationClientIdProperty =
                    optionsType.GetProperty("ApplicationClientId")
                    ?? throw new MissingMemberException(optionsType.FullName, "ApplicationClientId");
                applicationClientIdProperty.SetValue(options, applicationClientId);
            }

            if (useWamBroker is bool useWam)
            {
                PropertyInfo useWamBrokerProperty = optionsType.GetProperty("UseWamBroker")
                    ?? throw new MissingMemberException(optionsType.FullName, "UseWamBroker");
                useWamBrokerProperty.SetValue(options, useWam);
            }

            return optionsCtor.Invoke([options]) as SqlAuthenticationProvider;
        }

        #endregion

        #region Bootstrap, Configuration and Registration Methods

#pragma warning disable IL2026, IL3050
        internal void EnsureBootstrapped(
            Func<string, object?>? getSection = null,
            Func<Assembly?>? loadAzureAssembly = null)
        {
            lock (_sync)
            {
                // Cached failures take precedence over in-progress or completed bootstrap state.
                _bootstrapFailure?.Throw();
                // Waiting here would deadlock callbacks that wait for cross-thread registry access.
                if (_bootstrapCompleted || _bootstrapInProgress)
                {
                    return;
                }
                _bootstrapInProgress = true;
            }
            try
            {
                if (AuthenticationFeatureSwitches.EnableAppConfig)
                {
                    try
                    {
                        ApplyConfiguration(SqlAuthenticationConfiguration.Load(getSection));
                    }
                    catch (Exception e) when (ExceptionHelpers.IsRecoverableException(e))
                    {
                        SqlClientEventSource.Log.TryTraceEvent(
                            "Authentication configuration could not be loaded or applied; " +
                            "continuing with Azure discovery if enabled. Correct app.config " +
                            "and restart the application to retry configuration. Error: {0}", e);
                    }
                }
                if (AuthenticationFeatureSwitches.EnableAzureExtensionDiscovery)
                {
                    LoadAzureExtension(loadAzureAssembly ?? LoadAzureExtensionAssembly);
                }
                lock (_sync)
                {
                    _bootstrapCompleted = true;
                }
            }
            catch (Exception e) when (ExceptionHelpers.IsRecoverableException(e))
            {
                SqlClientEventSource.Log.TryTraceEvent("Authentication bootstrap failed: {0}", e);
                lock (_sync)
                {
                    _bootstrapFailure = ExceptionDispatchInfo.Capture(e);
                }
                throw;
            }
            finally
            {
                lock (_sync)
                {
                    _bootstrapInProgress = false;
                }
            }
        }
#pragma warning restore IL2026, IL3050

        /// <summary>Loads the Azure extension with the same identity checks as attestation.</summary>
        /// <returns>The trusted Azure assembly, or null if it is unavailable.</returns>
        [RequiresUnreferencedCode("Azure extension discovery loads an assembly by name.")]
        private static Assembly? LoadAzureExtensionAssembly() =>
            AzureExtensionLoader.Load(nameof(SqlAuthenticationProviderRegistry));

        [RequiresUnreferencedCode("Configured initializer and provider types are loaded by name.")]
        [RequiresDynamicCode("Configured initializer and providers are constructed dynamically.")]
        internal void ApplyConfiguration(SqlAuthenticationConfiguration configuration)
        {
            // Retain the settings before callbacks run so reentrant discovery sees their overrides.
            _configuration = configuration;
            string initializerTypeName = configuration.InitializerType;
            IReadOnlyList<ProviderSettings> providers = configuration.Providers;

            // Run the initializer first so explicit configured provider entries take final precedence.
            if (!string.IsNullOrEmpty(initializerTypeName))
            {
                try
                {
                    var initializerType = Type.GetType(initializerTypeName, throwOnError: true)!;
                    var initializer = Activator.CreateInstance(initializerType)
                        as SqlAuthenticationInitializer
                        ?? throw AuthenticationStrings.InvalidAuthenticationInitializerInstance();

                    // Only registrations made during this callback inherit Config precedence.
                    Volatile.Write(ref _initializerThreadId, Environment.CurrentManagedThreadId);
                    try
                    {
                        initializer.Initialize();
                    }
                    finally
                    {
                        Volatile.Write(ref _initializerThreadId, 0);
                    }
                    SqlClientEventSource.Log.TryTraceEvent(
                        "SqlAuthenticationProviderRegistry | Created user-defined " +
                        "SqlAuthenticationInitializer.");
                }
                catch (Exception e) when (ExceptionHelpers.IsRecoverableException(e))
                {
                    lock (_sync)
                    {
                        _initializerFailure = ExceptionDispatchInfo.Capture(e);
                    }
                    SqlClientEventSource.Log.TryTraceEvent(
                        "SqlAuthenticationProviderRegistry | Could not create or run configured " +
                        "authentication initializer '{0}'; continuing with configured providers. " +
                        "Check the type name, public parameterless constructor and initializer " +
                        "implementation. Error: {1}", initializerTypeName, e);
                }
            }
            else
            {
                SqlClientEventSource.Log.TryTraceEvent(
                    "SqlAuthenticationProviderRegistry | No user-defined " +
                    "SqlAuthenticationInitializer found.");
            }

            // These entries remain configuration-owned after the initializer callback has returned.
            if (providers.Count > 0)
            {
                foreach (ProviderSettings providerSettings in providers)
                {
                    SqlAuthenticationMethod? authentication = null;
                    try
                    {
                        authentication =
                            SqlAuthenticationConfiguration.AuthenticationEnumFromString(
                                providerSettings.Name);
                        var providerType = Type.GetType(providerSettings.Type, throwOnError: true)!;
                        var provider = Activator.CreateInstance(providerType) as SqlAuthenticationProvider
                            ?? throw AuthenticationStrings.InvalidAuthenticationProviderInstance();
                        if (!Register(authentication.Value, provider, RegistrationTier.Config))
                        {
                            throw AuthenticationStrings.CannotRegisterAuthProvider(
                                providerSettings.Name, providerSettings.Type);
                        }
                        SqlClientEventSource.Log.TryTraceEvent(
                            "SqlAuthenticationProviderRegistry | Added user-defined auth provider: {0} " +
                            "for authentication {1}.",
                            providerSettings.Type, authentication);
                    }
                    catch (Exception e) when (ExceptionHelpers.IsRecoverableException(e))
                    {
                        if (authentication.HasValue)
                        {
                            lock (_sync)
                            {
                                _configurationFailures[authentication.Value] =
                                    ExceptionDispatchInfo.Capture(e);
                            }
                        }
                        SqlClientEventSource.Log.TryTraceEvent(
                            "SqlAuthenticationProviderRegistry | Could not apply configured " +
                            "authentication provider '{0}' for method '{1}'; skipping this entry. " +
                            "Check the type name, public parameterless constructor, supported " +
                            "method and registration callbacks. Error: {2}",
                            providerSettings.Type, providerSettings.Name, e);
                    }
                }
            }
            else
            {
                SqlClientEventSource.Log.TryTraceEvent(
                    "SqlAuthenticationProviderRegistry | No user-defined auth providers.");
            }
        }

        internal bool Register(
            SqlAuthenticationMethod authenticationMethod,
            SqlAuthenticationProvider provider,
            RegistrationTier tier = RegistrationTier.Application)
        {
            // Initializers use the public API, but their registrations belong to configuration.
            // Leave explicitly supplied Default and Config tiers unchanged.
            if (tier == RegistrationTier.Application && IsInvokingConfiguredInitializer)
            {
                tier = RegistrationTier.Config;
            }

            if (!provider.IsSupported(authenticationMethod))
            {
                throw AuthenticationStrings.UnsupportedAuthenticationByProvider(
                    authenticationMethod.ToString(), provider.GetType().FullName!);
            }
            while (true)
            {
                ProviderRegistration? registration;
                ExceptionDispatchInfo? failure;
                bool failedConfiguration;
                bool refusedPrecedence;
                lock (_sync)
                {
                    _providers.TryGetValue(authenticationMethod, out registration);
                    _configurationFailures.TryGetValue(authenticationMethod, out failure);
                    failedConfiguration = tier == RegistrationTier.Default &&
                        (failure is not null || _initializerFailure is not null);
                    refusedPrecedence = registration is not null &&
                        ((failure is null && registration.Tier > tier) ||
                        (tier == RegistrationTier.Default && registration.Tier == tier));
                }
                if (failedConfiguration)
                {
                    SqlClientEventSource.Log.TryTraceEvent(
                        "Authentication default registration refused for {0}: configuration " +
                        "activation failed. Register a provider explicitly to recover this method.",
                        authenticationMethod);
                    return false;
                }
                if (refusedPrecedence)
                {
                    SqlClientEventSource.Log.TryTraceEvent(
                        "Authentication registration refused for {0}: existing tier {1} takes " +
                        "precedence over {2}. To change a configuration-owned provider, update " +
                        "app.config or its initializer rather than overriding it with an application " +
                        "registration.",
                        authenticationMethod, registration!.Tier, tier);
                    return false;
                }
                if (registration is not null)
                {
                    registration.Provider.BeforeUnload(authenticationMethod);
                    lock (_sync)
                    {
                        if (!_providers.TryGetValue(authenticationMethod, out var current) ||
                            !ReferenceEquals(current, registration))
                        {
                            continue;
                        }
                    }
                    provider.BeforeLoad(authenticationMethod);
                }
                lock (_sync)
                {
                    _providers.TryGetValue(authenticationMethod, out var current);
                    _configurationFailures.TryGetValue(authenticationMethod, out var currentFailure);
                    if (!ReferenceEquals(current, registration) ||
                        !ReferenceEquals(currentFailure, failure) ||
                        (tier == RegistrationTier.Default && _initializerFailure is not null))
                    {
                        continue;
                    }
                    _providers[authenticationMethod] = new ProviderRegistration(provider, tier);
                    _configurationFailures.Remove(authenticationMethod);
                }
                SqlClientEventSource.Log.TryTraceEvent(
                    "Authentication provider registered for {0}: provider {1}, tier {2}.",
                    authenticationMethod, provider.GetType().FullName, tier);
                return true;
            }
        }

        #endregion
    }
}
