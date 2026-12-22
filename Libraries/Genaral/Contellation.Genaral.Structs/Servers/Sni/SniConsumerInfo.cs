using System.Runtime.InteropServices;

namespace Contellation.Genaral.Structs.Servers
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct SniConsumerInfo
    {
        public int DefaultUserDataLength;
        public IntPtr ConsumerKey;
        public IntPtr fnReadComp;
        public IntPtr fnWriteComp;
        public IntPtr fnTrace;
        public IntPtr fnAcceptComp;
        public uint dwNumProts;
        public IntPtr rgListenInfo;
        public IntPtr NodeAffinity;
    }
}
