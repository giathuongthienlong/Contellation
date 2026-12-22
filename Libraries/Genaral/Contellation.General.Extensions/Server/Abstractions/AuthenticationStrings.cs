using Contellation.General.Event.Server;
using System.Configuration;
using System.Globalization;
using System.Resources;
using System.Text;

namespace Contellation.General.Extensions.Server
{
    internal static class AuthenticationStrings
    {
        private static readonly ResourceManager s_resources = new(
            "Microsoft.Data.SqlClient.Authentication.Strings", typeof(AuthenticationStrings).Assembly);

        internal static string Format(string key, params object[] args)
        {
            try
            {
                string? format = s_resources.GetString(key, CultureInfo.CurrentUICulture);
                if (format is not null)
                {
                    return string.Format(CultureInfo.CurrentCulture, format, args);
                }

                SqlClientEventSource.Log.TryTraceEvent(
                    "AuthenticationStrings.Format | Resource '{0}' was not found. Check the authentication resource keys and deployed resource assemblies; using a fallback message.",
                    key);
            }
            catch (Exception e) when (ExceptionHelpers.IsRecoverableException(e))
            {
                SqlClientEventSource.Log.TryTraceEvent(
                    "AuthenticationStrings.Format | Resource '{0}' could not be formatted ({1}). Check the deployed resource assemblies, format placeholders and argument values; using a fallback message.",
                    key, e.GetType().FullName);
            }

            args ??= Array.Empty<object>();
            var builder = new StringBuilder();
            builder.Append(key ?? "<null>").Append(": [");
            for (int i = 0; i < args.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(FormatArgument(args[i]));
            }
            return builder.Append(']').ToString();
        }

        internal static string FormatArgument(object? argument)
        {
            if (argument is null)
            {
                return "<null>";
            }

            try
            {
                return string.Format(CultureInfo.CurrentCulture, "{0}", argument);
            }
            catch (Exception e) when (ExceptionHelpers.IsRecoverableException(e))
            {
                string typeName = argument.GetType().FullName ?? argument.GetType().Name;
                SqlClientEventSource.Log.TryTraceEvent(
                    "AuthenticationStrings.Format | Argument of type '{0}' could not be formatted ({1}); using a type-name placeholder. Check the argument's formatting implementation.",
                    typeName, e.GetType().FullName);
                return "<unformattable: " + typeName + ">";
            }
        }

        internal static ArgumentException CannotCreateAuthProvider(string authentication, string type, Exception e) =>
            new ArgumentException(Format("SQL_CannotCreateAuthProvider", authentication, type), e);

        internal static ArgumentException CannotCreateSqlAuthInitializer(string type, Exception e) =>
            new ArgumentException(Format("SQL_CannotCreateAuthInitializer", type), e);

        internal static NotSupportedException UnsupportedAuthenticationByProvider(string authentication, string type) =>
            new NotSupportedException(Format("SQL_UnsupportedAuthenticationByProvider", type, authentication));

        internal static NotSupportedException UnsupportedAuthentication(string authentication) =>
            new NotSupportedException(Format("SQL_UnsupportedAuthentication", authentication));

        internal static ConfigurationErrorsException InvalidAuthenticationProviderCollection() =>
            new ConfigurationErrorsException(Format("SQL_InvalidAuthenticationProviderCollection"));

        internal static ConfigurationErrorsException InvalidAuthenticationBrokerValue(string value) =>
            new ConfigurationErrorsException(Format("SQL_InvalidAuthenticationBrokerValue", value));

        internal static ConfigurationErrorsException MissingAuthenticationConfigurationProperty(string name) =>
            new ConfigurationErrorsException(Format("SQL_MissingAuthenticationConfigurationProperty", name));

        internal static ConfigurationErrorsException InvalidAuthenticationConfigurationPropertyType(string name) =>
            new ConfigurationErrorsException(Format("SQL_InvalidAuthenticationConfigurationPropertyType", name));

        internal static ConfigurationErrorsException InvalidAuthenticationConfigurationHandler(
            string name, string expectedType, string actualType) =>
            new ConfigurationErrorsException(Format(
                "SQL_InvalidAuthenticationConfigurationHandler", name, expectedType, actualType));

        internal static InvalidOperationException InvalidAuthenticationInitializerInstance() =>
            new InvalidOperationException(Format("SQL_InvalidAuthenticationInitializerInstance"));

        internal static InvalidOperationException InvalidAuthenticationProviderInstance() =>
            new InvalidOperationException(Format("SQL_InvalidAuthenticationProviderInstance"));

        internal static InvalidOperationException CannotRegisterAuthProvider(string authentication, string type) =>
            new InvalidOperationException(Format("SQL_CannotRegisterAuthProvider", authentication, type));
    }
}
