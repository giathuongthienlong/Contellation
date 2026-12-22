using Contellation.Genaral.Servers.Core.SqlClient.NativeSni;
using System;
using System.Collections.Generic;
using System.Text;
#if NETFRAMEWORK

namespace Contellation.Genaral.Structs.Servers.Parser
{
    internal readonly ref struct PacketHandle
    {
        /// <summary>
        /// PacketHandle is transporting a native pointer. The NativePointer field is valid.
        /// A PacketHandle has this type when managed code is referencing a pointer to a
        /// packet which has been read from the native SNI layer.
        /// </summary>
        public const int NativePointerType = 1;

        /// <summary>
        /// PacketHandle is transporting a native packet. The NativePacket field is valid.
        /// A PacketHandle has this type when managed code is directly referencing a packet
        /// which is due to be passed to the native SNI layer.
        /// </summary>
        public const int NativePacketType = 2;

        // @TODO: To auto-properties
        public readonly SNIPacket NativePacket;
        public readonly IntPtr NativePointer;
        public readonly int Type;

        private PacketHandle(IntPtr nativePointer, SNIPacket nativePacket, int type)
        {
            Type = type;
            NativePointer = nativePointer;
            NativePacket = nativePacket;
        }

        public static PacketHandle FromNativePacket(SNIPacket nativePacket) =>
            new PacketHandle(nativePointer: IntPtr.Zero, nativePacket, NativePacketType);

        public static PacketHandle FromNativePointer(IntPtr nativePointer) =>
            new PacketHandle(nativePointer, nativePacket: null, NativePointerType);
    }
}

#endif