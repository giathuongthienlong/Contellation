using Contellation.Genaral.Interops.Servers.Windows;
using System.Runtime.InteropServices;

namespace Contellation.Genaral.Structs.Servers
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct AuthProviderInfo
    {
        public uint flags;
        [MarshalAs(UnmanagedType.Bool)]
        public bool tlsFirst;
        public object certContext;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string certId;
        [MarshalAs(UnmanagedType.Bool)]
        public bool certHash;
        public object clientCertificateCallbackContext;
        public SqlClientCertificateDelegate clientCertificateCallback;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string serverCertFileName;
    }
}
