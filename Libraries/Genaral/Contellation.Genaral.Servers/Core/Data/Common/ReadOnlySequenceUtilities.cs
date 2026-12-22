using System.Buffers;
using System.Buffers.Binary;

namespace Core.Data.Common
{
    internal static class ReadOnlySequenceUtilities
    {
        public static bool ReadByte(this ref ReadOnlySequence<byte> sequence, ref ReadOnlySpan<byte> currSpan, ref long currPos, out byte value)
        {
            if (sequence.Length < sizeof(byte))
            {
                value = default;
                return false;
            }

            currPos += sizeof(byte);
            if (currSpan.Length >= sizeof(byte))
            {
                value = currSpan[0];

                sequence = sequence.Slice(sizeof(byte));
                currSpan = currSpan.Slice(sizeof(byte));

                return true;
            }
            else
            {
                Span<byte> buffer = stackalloc byte[sizeof(byte)];

                sequence.Slice(0, sizeof(byte)).CopyTo(buffer);
                value = buffer[0];

                sequence = sequence.Slice(sizeof(byte));
                currSpan = sequence.First.Span;

                return true;
            }
        }


        public static bool ReadLittleEndian(this ref ReadOnlySequence<byte> sequence, ref ReadOnlySpan<byte> currSpan, ref long currPos, out ushort value)
        {
            if (sequence.Length < sizeof(ushort))
            {
                value = default;
                return false;
            }

            currPos += sizeof(ushort);
            if (currSpan.Length >= sizeof(ushort))
            {
                value = BinaryPrimitives.ReadUInt16LittleEndian(currSpan);

                sequence = sequence.Slice(sizeof(ushort));
                currSpan = currSpan.Slice(sizeof(ushort));

                return true;
            }
            else
            {
                Span<byte> buffer = stackalloc byte[sizeof(ushort)];

                sequence.Slice(0, sizeof(ushort)).CopyTo(buffer);
                value = BinaryPrimitives.ReadUInt16LittleEndian(buffer);

                sequence = sequence.Slice(sizeof(ushort));
                currSpan = sequence.First.Span;

                return true;
            }
        }
    }
}
