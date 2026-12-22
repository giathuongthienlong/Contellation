using Core.Data.SqlClient.ManagedSni;
using Core.Data.SqlClient.NativeSni;

namespace Contellation.Genaral.Structs.Servers.Parser
{
    internal readonly ref struct PacketHandle
    {
        public const int NativePointerType = 1;

        public const int NativePacketType = 2;

        public const int ManagedPacketType = 3;

        public readonly SniPacket ManagedPacket;
        public readonly SNIPacket NativePacket;
        public readonly IntPtr NativePointer;
        public readonly int Type;

        private PacketHandle(IntPtr nativePointer, SNIPacket nativePacket, SniPacket managedPacket, int type)
        {
            Type = type;
            ManagedPacket = managedPacket;
            NativePointer = nativePointer;
            NativePacket = nativePacket;
        }

        public static PacketHandle FromManagedPacket(SniPacket managedPacket) =>
            new PacketHandle(nativePointer: IntPtr.Zero, nativePacket: null, managedPacket, ManagedPacketType);

        public static PacketHandle FromNativePacket(SNIPacket nativePacket) =>
            new PacketHandle(nativePointer: IntPtr.Zero, nativePacket, managedPacket: null, NativePacketType);

        public static PacketHandle FromNativePointer(IntPtr nativePointer) =>
            new PacketHandle(nativePointer, nativePacket: null, managedPacket: null, NativePointerType);
    }
}
