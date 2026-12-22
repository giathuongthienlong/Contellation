namespace Contellation.Genaral.Interops.Servers.Windows
{

#if NET

    using Microsoft.Win32.SafeHandles;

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
}
