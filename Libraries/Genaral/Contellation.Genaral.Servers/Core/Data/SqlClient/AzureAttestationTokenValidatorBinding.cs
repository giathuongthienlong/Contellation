using Contellation.General.Event.Server;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace Core.Data.SqlClient
{
    internal sealed class AzureAttestationTokenValidatorBinding
    {
        internal const int TokenValid = 0;

        internal const int TokenExpired = 1;

        internal const int TokenValidationFailed = 2;

        internal const int TokenInvalid = 3;

        internal const int SigningKeysUnavailable = 4;

        private const string ValidatorTypeName = "Core.Data.SqlClient.Extensions.Azure.AzureAttestationTokenValidator";

        private static readonly Lazy<AzureAttestationTokenValidatorBinding?> s_instance =
            new(Bind, LazyThreadSafetyMode.ExecutionAndPublication);

        internal delegate int ValidateTokenDelegate(string attestationToken, string attestationInstanceUrl, bool forceRefreshSigningKeys, out Exception? error);

        internal AzureAttestationTokenValidatorBinding(
            ValidateTokenDelegate validateToken,
            Func<string, string, bool, CancellationToken, Task<Tuple<int, Exception?>>> validateTokenAsync,
            Func<string, Dictionary<string, string>> readClaims)
        {
            ValidateToken = validateToken;
            ValidateTokenAsync = validateTokenAsync;
            ReadClaims = readClaims;
        }

        internal static AzureAttestationTokenValidatorBinding? Instance => s_instance.Value;

        internal ValidateTokenDelegate ValidateToken { get; }

        internal Func<string, string, bool, CancellationToken, Task<Tuple<int, Exception?>>> ValidateTokenAsync { get; }

        internal Func<string, Dictionary<string, string>> ReadClaims { get; }

#if NET
        [DynamicDependency(DynamicallyAccessedMemberTypes.NonPublicMethods, ValidatorTypeName, AzureExtensionLoader.AssemblyName)]
        [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2026",
            Justification = "The validator type is preserved by the DynamicDependency above.")]
        [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2035",
            Justification = "The Azure extension is optional; when the app doesn't include it, Bind returns null.")]
#endif
        private static AzureAttestationTokenValidatorBinding? Bind()
        {
            try
            {
                Assembly? assembly = AzureExtensionLoader.Load(nameof(AzureAttestationTokenValidatorBinding));
                if (assembly is null)
                {
                    return null;
                }

                Type? type = assembly.GetType(ValidatorTypeName);
                if (type is null)
                {
                    SqlClientEventSource.Log.TryTraceEvent(
                        nameof(AzureAttestationTokenValidatorBinding) +
                        ": Azure extension does not contain class={0}; " +
                        "Azure Attestation is not available",
                        ValidatorTypeName);
                    return null;
                }

                AzureAttestationTokenValidatorBinding binding = new AzureAttestationTokenValidatorBinding(
                    CreateDelegate<ValidateTokenDelegate>(type, "ValidateToken"),
                    CreateDelegate<Func<string, string, bool, CancellationToken, Task<Tuple<int, Exception?>>>>(type, "ValidateTokenAsync"),
                    CreateDelegate<Func<string, Dictionary<string, string>>>(type, "ReadClaims"));

                SqlClientEventSource.Log.TryTraceEvent(
                    nameof(AzureAttestationTokenValidatorBinding) +
                    ": Bound to class={0} in Azure extension assembly={1}; " +
                    "Azure Attestation is available",
                    ValidatorTypeName,
                    assembly.GetName());

                return binding;
            }

            catch (Exception ex)
            when (ex is
                      AmbiguousMatchException or
                      ArgumentException or
                      BadImageFormatException or
                      FileLoadException or
                      FileNotFoundException or
                      MemberAccessException or
                      MissingMethodException or
                      NotSupportedException or
                      TypeInitializationException or
                      TypeLoadException)
            {
                SqlClientEventSource.Log.TryTraceEvent(
                    nameof(AzureAttestationTokenValidatorBinding) +
                    ": Azure extension assembly={0} not found or not usable; " +
                    "Azure Attestation is not available; {1}: {2}",
                    AzureExtensionLoader.AssemblyName,
                    ex.GetType().Name,
                    ex.Message);
                return null;
            }
        }

#if NET
        [UnconditionalSuppressMessage("ReflectionAnalysis", "IL2070",
            Justification = "Only called from Bind, whose DynamicDependency preserves the validator's non-public methods.")]
#endif
        private static T CreateDelegate<T>(Type type, string methodName)
            where T : Delegate
        {
            MethodInfo method = type.GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new MissingMethodException(type.FullName, methodName);

            return (T)Delegate.CreateDelegate(typeof(T), method);
        }
    }
}
