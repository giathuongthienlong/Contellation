using System.Runtime.InteropServices;

namespace Contellation.Genaral.Structs.Servers
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct FileFullEaInformation
    {
        internal uint NextEntryOffset;

        internal byte Flags;

        internal byte EaNameLength;

        internal ushort EaValueLength;

    }
}
