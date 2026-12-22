#if NETFRAMEWORK
using System.Runtime.InteropServices;
using System.Security;

namespace Contellation.Genaral.Interops.Servers.Windows
{
    [SuppressUnmanagedCodeSecurity]
    internal static class Kernel32Safe
    {
        private const string Kernel32 = "kernel32.dll";

        [DllImport(Kernel32, CharSet = CharSet.Auto)]
        internal static extern int GetCurrentProcessId();

        [DllImport(Kernel32, CharSet = CharSet.Ansi, BestFitMapping = false, ThrowOnUnmappableChar = true, SetLastError = true)]
        internal static extern IntPtr GetProcAddress(IntPtr HModule, [MarshalAs(UnmanagedType.LPStr), In] string funcName);
    }
}

#endif