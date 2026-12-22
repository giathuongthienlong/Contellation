using Contellation.Genaral.Interops.Servers.Windows;
using System.Runtime.InteropServices;

namespace Contellation.Genaral.Structs.Servers
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct ConsumerInfo
    {
        internal int defaultBufferSize;
        internal SqlAsyncCallbackDelegate readDelegate;
        internal SqlAsyncCallbackDelegate writeDelegate;
        internal IntPtr key;
    }
}
