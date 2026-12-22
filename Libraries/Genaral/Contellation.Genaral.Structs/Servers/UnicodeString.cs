using System.Runtime.InteropServices;

namespace Contellation.Genaral.Structs.Servers
{
    [StructLayout(LayoutKind.Sequential)]
    internal unsafe struct UnicodeString
    {
        internal ushort Length;

        internal ushort MaximumLength;

        internal char* Buffer;

        public UnicodeString(char* buffer, int length)
        {
            Length = checked((ushort)(length * sizeof(char)));
            MaximumLength = checked((ushort)(length * sizeof(char)));
            Buffer = buffer;
        }
    }
}
