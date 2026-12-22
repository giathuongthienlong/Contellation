using Contellation.Genaral.Enums.Server;
using System.Runtime.InteropServices;

namespace Contellation.Genaral.Structs.Servers
{
    [StructLayout(LayoutKind.Sequential)]
    internal unsafe struct SniClientConsumerInfo
    {
        public SniConsumerInfo ConsumerInfo;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string wszConnectionString;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string HostNameInCertificate;
        public Prefix networkLibrary;
        public byte* szSPN;
        public uint cchSPN;
        public byte* szInstanceName;
        public uint cchInstanceName;
        [MarshalAs(UnmanagedType.Bool)]
        public bool fOverrideLastConnectCache;
        [MarshalAs(UnmanagedType.Bool)]
        public bool fSynchronousConnection;
        public int timeout;
        [MarshalAs(UnmanagedType.Bool)]
        public bool fParallel;
        public TransparentNetworkResolutionMode transparentNetworkResolution;
        public int totalTimeout;
        public bool isAzureSqlServerEndpoint;
        public SqlConnectionIPAddressPreference ipAddressPreference;
        public SniDnsCacheInfo DNSCacheInfo;
    }
}
