using System.Buffers;

namespace Core.Data.SqlClient.Utilities
{
    internal static class ObjectPools
    {
        private static readonly Lazy<ObjectPool<ArrayBufferWriter<byte>>> s_bufferWriterPool =
            new(() => new ObjectPool<ArrayBufferWriter<byte>>(
                maximumRetained: 20,
                onCreate: () => new ArrayBufferWriter<byte>(),
                onReturned: bufferWriter => bufferWriter.Clear()));

        internal static ObjectPool<ArrayBufferWriter<byte>> BufferWriter => s_bufferWriterPool.Value;
    }
}
