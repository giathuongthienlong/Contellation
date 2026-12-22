using Contellation.Genaral.Interops.Servers.Windows.Interop.Windows.Handles;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace Contellation.Genaral.Interops.Servers.Windows
{
    internal static class Kernel32
    {
        internal const ushort FILE_DEVICE_FILE_SYSTEM = 0x0009;
        internal const uint SEM_FAILCRITICALERRORS = 1;

        private const string DllName = "kernel32.dll";

        internal static uint CtlCode(ushort deviceType, ushort function, byte method, byte access)
        {
            // MaxFunctionCode specifies the maximum value of the FunctionCode field in the FSCTLs (or IOCTLs for IOCTL tests). The maximum possible value is 4095.
            // See https://docs.microsoft.com/en-us/windows-hardware/drivers/develop/how-to-select-and-configure-the-device-fundamental-tests
            if (function > 4095)
            {
                throw ADP.ArgumentOutOfRange("function");
            }

            return (uint)((deviceType << 16) | (access << 14) | (function << 2) | method);
        }

        [DllImport(DllName, CharSet = CharSet.Unicode, SetLastError = true)]
        internal static extern bool DeviceIoControl(
            SafeFileHandle fileHandle,
            uint ioControlCode,
            IntPtr inBuffer,
            uint cbInBuffer,
            IntPtr outBuffer,
            uint cbOutBuffer,
            out uint cbBytesReturned,
            IntPtr overlapped);

#if NET
        [DllImport(DllName, ExactSpelling = true, SetLastError = true)]
        public static extern bool FreeLibrary([In] IntPtr hModule);
#endif

        [DllImport(DllName, SetLastError = true)]
        internal static extern int GetFileType(SafeHandle hFile);

#if NETFRAMEWORK
        [DllImport(DllName, SetLastError = true, CharSet = CharSet.Unicode)]
        internal static extern int GetFullPathName(
            string path,
            int numBufferChars,
            StringBuilder buffer,
            IntPtr lpFilePartOrNull);
#endif

#if NET
        [DllImport(DllName, CharSet = CharSet.Ansi, BestFitMapping = false)]
        public static extern IntPtr GetProcAddress(IntPtr hModule, string lpProcName);

        [DllImport(DllName, CharSet = CharSet.Ansi, BestFitMapping = false)]
        public static extern IntPtr GetProcAddress(SafeLibraryHandle hModule, string lpProcName);

        [DllImport(DllName, ExactSpelling = true, CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern SafeLibraryHandle LoadLibraryExW([In] string lpwLibFileName, [In] IntPtr hFile, [In] uint dwFlags);
#endif

        [DllImport(DllName, SetLastError = true, ExactSpelling = true)]
        internal static extern bool SetThreadErrorMode(uint dwNewMode, out uint lpOldMode);

        [DllImport(DllName, ExactSpelling = true, SetLastError = true)]
        internal static extern void SetLastError(uint error);
    }
}
