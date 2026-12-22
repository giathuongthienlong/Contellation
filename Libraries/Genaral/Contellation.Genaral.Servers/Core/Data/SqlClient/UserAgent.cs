using Contellation.Genaral.Enums.Server.SqlClient;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Core.Data.SqlClient
{
    internal static class UserAgent
    {
        #region Properties

        internal static string Value { get; }

        internal static ReadOnlyMemory<byte> Ucs2Bytes { get; }

        #endregion Properties

        #region Helpers

        internal static ReadOnlyMemory<byte> GetUcs2Bytes(RegisteredApplication app)
        {
            if (app == RegisteredApplication.Unknown)
            {
                return Ucs2Bytes;
            }

            AppPayload? cached = Volatile.Read(ref s_appPayload);
            if (cached is not null && cached.App == app)
            {
                return cached.Ucs2Bytes;
            }

            ReadOnlyMemory<byte> bytes = Encoding.Unicode.GetBytes(BuildPayload(app));
            Volatile.Write(ref s_appPayload, new AppPayload(app, bytes));

            return bytes;
        }

        private static string BuildPayload(RegisteredApplication app) =>
            Build(
                MaxLenOverall,
                PayloadVersion,
                DriverName,
                ThisAssembly.PackageVersion,
                RuntimeInformation.ProcessArchitecture,
                s_osType,
                RuntimeInformation.OSDescription,
                RuntimeInformation.FrameworkDescription,
                (ushort)app,
                (ulong)SqlClientDriverPropertiesResolver.Current);

        static UserAgent()
        {
            string osType = Unknown;
            if (OsConstants.IsWindows)
            {
                osType = Windows;
            }
            else if (OsConstants.IsLinux)
            {
                osType = Linux;
            }
            else if (OsConstants.IsMacOS)
            {
                osType = macOS;
            }
#if NET
            else if (OsConstants.IsFreeBSD)
            {
                osType = FreeBSD;
            }
#endif

            s_osType = osType;

            // Build it!
            Value = BuildPayload(RegisteredApplication.Unknown);

            Ucs2Bytes = Encoding.Unicode.GetBytes(Value);
        }

        internal static string Build(
            ushort maxLen,
            string payloadVersion,
            string driverName,
            string driverVersion,
            Architecture arch,
            string osType,
            string osInfo,
            string runtimeInfo,
            ushort appId,
            ulong driverProperties)
        {
            string result;

            payloadVersion = Truncate(Clean(payloadVersion), MaxLenPayloadVersion);
            driverName = Truncate(Clean(driverName), MaxLenDriverName);

            try
            {
                StringBuilder name = new StringBuilder(maxLen);

                name.Append(payloadVersion);
                name.Append('|');
                name.Append(driverName);
                name.Append('|');

                name.Append(Truncate(Clean(driverVersion), MaxLenDriverVersion));
                name.Append('|');

                name.Append(Truncate(Clean(arch.ToString()), MaxLenArch));
                name.Append('|');

                name.Append(Truncate(Clean(osType), MaxLenOsType));
                name.Append('|');

                name.Append(Truncate(Clean(osInfo), MaxLenOsInfo));
                name.Append('|');

                name.Append(Truncate(Clean(runtimeInfo), MaxLenRuntimeInfo));
                name.Append('|');

                name.Append(FormatHex(appId));
                name.Append('|');

                name.Append(FormatHex(driverProperties));

                result = name.ToString();
            }
            catch (ArgumentOutOfRangeException)
            {
                result =
                    $"{payloadVersion}|{driverName}|{Unknown}|{Unknown}|" +
                    $"{Unknown}|{Unknown}|{Unknown}|{FormatHex(appId)}|" +
                    $"{FormatHex(driverProperties)}";
            }

            if (result.Length > maxLen)
            {
                result = result.Substring(0, maxLen);
            }

            return result;
        }

        internal static string Clean(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)
#if NETFRAMEWORK
            || value == null
#endif
                )
            {
                return Unknown;
            }

            value = value.Trim();

            try
            {
                StringBuilder cleaned = new StringBuilder(value.Length);
                foreach (char c in value)
                {
                    if (
#if NET
                        char.IsAsciiLetter(c)
                        || char.IsAsciiDigit(c)
#else
                    (c >= 'A' && c <= 'Z')
                    || (c >= 'a' && c <= 'z')
                    || (c >= '0' && c <= '9')
#endif
                        || c == ' '
                        || c == '.'
                        || c == '+'
                        || c == '_'
                        || c == '-')
                    {
                        cleaned.Append(c);
                    }
                    else
                    {
                        cleaned.Append('_');
                    }
                }

                return cleaned.ToString();
            }
            catch (ArgumentOutOfRangeException)
            {
                // value.
                return Unknown;
            }
        }

        internal static string FormatHex(ulong value) =>
            value.ToString("X", CultureInfo.InvariantCulture);

        internal static string Truncate(string value, ushort maxLength)
        {
            if (value.Length <= maxLength)
            {
                return value;
            }

            return value.Substring(0, maxLength);
        }

        #endregion Helpers

        #region Private Fields

        private const string PayloadVersion = "2";

        private const string DriverName = "MS-MDS";

        private const ushort MaxLenOverall = 256;

        private const ushort MaxLenPayloadVersion = 2;
        private const ushort MaxLenDriverName = 12;
        private const ushort MaxLenDriverVersion = 24;
        private const ushort MaxLenArch = 10;
        private const ushort MaxLenOsType = 10;
        private const ushort MaxLenOsInfo = 44;
        private const ushort MaxLenRuntimeInfo = 44;

        private const string Windows = "Windows";
        private const string Linux = "Linux";
        private const string macOS = "macOS";
#if NET
        private const string FreeBSD = "FreeBSD";
#endif

        private const string Unknown = "Unknown";

        private static readonly string s_osType;

        private static AppPayload? s_appPayload;

        private sealed class AppPayload
        {
            internal AppPayload(RegisteredApplication app, ReadOnlyMemory<byte> ucs2Bytes)
            {
                App = app;
                Ucs2Bytes = ucs2Bytes;
            }

            internal RegisteredApplication App { get; }

            internal ReadOnlyMemory<byte> Ucs2Bytes { get; }
        }

        #endregion Private Fields
    }
}
