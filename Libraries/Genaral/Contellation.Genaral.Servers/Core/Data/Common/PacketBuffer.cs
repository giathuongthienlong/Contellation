using System.Buffers;

namespace Core.Data.Common
{
    internal sealed class PacketBuffer : ReadOnlySequenceSegment<byte>
    {
        public PacketBuffer(ReadOnlyMemory<byte> buffer, PacketBuffer? previous)
        {
            Memory = buffer;

            if (previous is not null)
            {
                previous.Next = this;
                RunningIndex = previous.RunningIndex + previous.Memory.Length;
            }
            else
            {
                RunningIndex = 0;
            }
        }
    }
}
