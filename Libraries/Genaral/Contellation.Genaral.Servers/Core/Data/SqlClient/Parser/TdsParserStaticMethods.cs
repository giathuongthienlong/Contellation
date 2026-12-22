using Core.Data.Common;
using System.Globalization;

namespace Core.Data.SqlClient.Parser
{
    internal sealed class TdsParserStaticMethods
    {

        private TdsParserStaticMethods() { }

        internal static void AliasRegistryLookup(ref string host, ref string protocol)
        {
            if (!string.IsNullOrEmpty(host))
            {
                const String folder = "SOFTWARE\\Microsoft\\MSSQLServer\\Client\\ConnectTo";
                string aliasLookup = (string)ADP.LocalMachineRegistryValue(folder, host);
                if (!string.IsNullOrEmpty(aliasLookup))
                {
                    int index = aliasLookup.IndexOf(',');

                    if (-1 != index)
                    {
                        string parsedProtocol = aliasLookup.Substring(0, index).ToLower(CultureInfo.InvariantCulture);

                        if (index + 1 < aliasLookup.Length)
                        {
                            string parsedAliasName = aliasLookup.Substring(index + 1);

                            // Fix bug 298286
                            if ("dbnetlib" == parsedProtocol)
                            {
                                index = parsedAliasName.IndexOf(':');
                                if (-1 != index && index + 1 < parsedAliasName.Length)
                                {
                                    parsedProtocol = parsedAliasName.Substring(0, index);
                                    if (SqlConnectionOptions.ValidProtocol(parsedProtocol))
                                    {
                                        protocol = parsedProtocol;
                                        host = parsedAliasName.Substring(index + 1);
                                    }
                                }
                            }
                            else
                            {
                                protocol = (string)SqlConnectionOptions.NetlibMapping()[parsedProtocol];
                                if (protocol != null)
                                {
                                    host = parsedAliasName;
                                }
                            }
                        }
                    }
                }
            }
        }

        internal static byte[] ObfuscatePassword(string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                return Array.Empty<byte>();
            }
            byte[] bObfuscated = new byte[password.Length << 1];
            int s;
            byte bLo;
            byte bHi;

            for (int i = 0; i < password.Length; i++)
            {
                s = (int)password[i];
                bLo = (byte)(s & 0xff);
                bHi = (byte)((s >> 8) & 0xff);
                bObfuscated[i << 1] = (byte)((((bLo & 0x0f) << 4) | (bLo >> 4)) ^ 0xa5);
                bObfuscated[(i << 1) + 1] = (byte)((((bHi & 0x0f) << 4) | (bHi >> 4)) ^ 0xa5);
            }
            return bObfuscated;
        }

        internal static byte[] ObfuscatePassword(byte[] password)
        {
            if (password == null || password.Length == 0)
            {
                return Array.Empty<byte>();
            }
            byte bLo;
            byte bHi;

            for (int i = 0; i < password.Length; i++)
            {
                bLo = (byte)(password[i] & 0x0f);
                bHi = (byte)(password[i] & 0xf0);
                password[i] = (byte)(((bHi >> 4) | (bLo << 4)) ^ 0xa5);
            }
            return password;
        }

        private const int NoProcessId = -1;
        private static int s_currentProcessId = NoProcessId;
        internal static int GetCurrentProcessIdForTdsLoginOnly()
        {
            if (s_currentProcessId == NoProcessId)
            {
                int processId;
#if NET
                processId = Environment.ProcessId;
#else
                using (System.Diagnostics.Process p = System.Diagnostics.Process.GetCurrentProcess())
                {
                    processId = p.Id;
                }
#endif
                System.Threading.Volatile.Write(ref s_currentProcessId, processId);
            }
            return s_currentProcessId;
        }


        internal static int GetCurrentThreadIdForTdsLoginOnly()
        {
            return Environment.CurrentManagedThreadId;
        }

        private static byte[] s_nicAddress = null;

        internal static byte[] GetNetworkPhysicalAddressForTdsLoginOnly()
        {
            if (s_nicAddress != null)
            {
                return s_nicAddress;
            }

            byte[] nicAddress = null;

            if (OsConstants.IsWindows)
            {

                const string key = "NetworkAddress";
                const string localKey = "NetworkAddressLocal";
                const string folder = "SOFTWARE\\Description\\Microsoft\\Rpc\\UuidTemporaryData";

                int result = 0;

                object temp = ADP.LocalMachineRegistryValue(folder, localKey);
                if (temp is int)
                {
                    result = (int)temp;
                }

                if (result <= 0)
                {
                    temp = ADP.LocalMachineRegistryValue(folder, key);
                    if (temp is byte[])
                    {
                        nicAddress = (byte[])temp;
                    }
                }
            }

            if (nicAddress == null)
            {
                nicAddress = new byte[TdsEnums.MAX_NIC_SIZE];
                Random random = new Random();
                random.NextBytes(nicAddress);
            }

            System.Threading.Interlocked.CompareExchange(ref s_nicAddress, nicAddress, null);

            return s_nicAddress;
        }

        internal static int GetTimeoutMilliseconds(long timeoutTime)
        {
            if (long.MaxValue == timeoutTime)
            {
                return -1;
            }

            long msecRemaining = ADP.TimerRemainingMilliseconds(timeoutTime);

            if (msecRemaining < 0)
            {
                return 0;
            }
            if (msecRemaining > (long)int.MaxValue)
            {
                return int.MaxValue;
            }
            return (int)msecRemaining;
        }

        internal static long GetTimeout(long timeoutMilliseconds)
        {
            long result;
            if (timeoutMilliseconds <= 0)
            {
                result = long.MaxValue;
            }
            else
            {
                try
                {
                    result = checked(ADP.TimerCurrent() + ADP.TimerFromMilliseconds(timeoutMilliseconds));
                }
                catch (OverflowException)
                {
                    result = long.MaxValue;
                }
            }
            return result;
        }

        internal static long GetTimeoutSeconds(int timeout) => GetTimeout((long)timeout * 1000L);

        internal static bool TimeoutHasExpired(long timeoutTime)
        {
            bool result = false;

            if (0 != timeoutTime && long.MaxValue != timeoutTime)
            {
                result = ADP.TimerHasExpired(timeoutTime);
            }
            return result;
        }

        internal static int NullAwareStringLength(string str)
        {
            if (str == null)
            {
                return 0;
            }
            else
            {
                return str.Length;
            }
        }

        internal static int GetRemainingTimeout(int timeout, long start)
        {
            if (timeout <= 0)
            {
                return timeout;
            }
            long remaining = ADP.TimerRemainingSeconds(start + ADP.TimerFromSeconds(timeout));
            if (remaining <= 0)
            {
                return 1;
            }
            else
            {
                return checked((int)remaining);
            }
        }
    }
}
