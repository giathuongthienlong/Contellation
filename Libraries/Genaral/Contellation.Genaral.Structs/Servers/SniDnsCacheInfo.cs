using System.Runtime.InteropServices;

namespace Contellation.Genaral.Structs.Servers
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct SniDnsCacheInfo
    {
        [MarshalAs(UnmanagedType.LPWStr)]
        public string wszCachedFQDN;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string wszCachedTcpIPv4;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string wszCachedTcpIPv6;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string wszCachedTcpPort;
    }
}
