using Contellation.Genaral.Enums.Server;
using System.Runtime.InteropServices;

namespace Contellation.Genaral.Structs.Servers
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct SniError
    {
        internal Provider provider;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 261)]
        internal string errorMessage;
        internal int nativeError;
        internal uint sniError;
        [MarshalAs(UnmanagedType.LPWStr)]
        internal string fileName;
        [MarshalAs(UnmanagedType.LPWStr)]
        internal string function;
        internal uint lineNumber;
    }
}
