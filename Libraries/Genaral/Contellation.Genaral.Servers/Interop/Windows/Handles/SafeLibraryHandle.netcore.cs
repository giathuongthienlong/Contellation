#if NET
using Microsoft.Win32.SafeHandles;

#if NET
using Interop.Windows.Handles;
#endif

namespace Interop.Windows.Handles
{
    internal sealed class SafeLibraryHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        internal SafeLibraryHandle() : base(true) { }

        protected override bool ReleaseHandle()
        {
            return Kernel32.Kernel32.FreeLibrary(handle);
        }
    }
}

#endif