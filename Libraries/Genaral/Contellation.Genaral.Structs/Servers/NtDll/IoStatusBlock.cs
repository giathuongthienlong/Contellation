using System.Runtime.InteropServices;

namespace Contellation.Genaral.Structs.Servers
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct IoStatusBlock
    {
        public IoStatus Status;

        public IntPtr Information;

        [StructLayout(LayoutKind.Explicit)]
        public struct IoStatus
        {
            [FieldOffset(0)]
            public uint Status;

            [FieldOffset(0)]
            public IntPtr Pointer;
        }
    }
}
