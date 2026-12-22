#if NET
using Core.Data.SqlClient.Utilities;
using System.Diagnostics;

namespace Core.Data.SqlClient.ManagedSni
{
    internal abstract class SniPhysicalHandle : SniHandle
    {
        protected const int DefaultPoolSize = 4;

        private static int s_packetId;

        private ObjectPool<SniPacket> _pool;

        protected SniPhysicalHandle(int poolSize = DefaultPoolSize)
        {
            _pool = new ObjectPool<SniPacket>(poolSize);
        }

        public override SniPacket RentPacket(int headerSize, int dataSize)
        {
            SniPacket packet;
            if (!_pool.TryGet(out packet))
            {
                int id = Interlocked.Increment(ref s_packetId);
                packet = new SniPacket(this, id);
            }
#if DEBUG
            else
            {
                Debug.Assert(packet != null, "dequeue returned null SNIPacket");
                Debug.Assert(!packet.IsActive, "SNIPacket _refcount must be 1 or a lifetime issue has occurred, trace with the #TRACE_HISTORY define");
                Debug.Assert(packet.IsInvalid, "dequeue returned valid packet");
                GC.ReRegisterForFinalize(packet);
            }
#if TRACE_HISTORY
            if (packet._history != null)
            {
                packet._history.Add(new SNIPacket.History { Action = SNIPacket.History.Direction.Rent, Stack = GetStackParts(), RefCount = packet._refCount });
            }
#endif
            Interlocked.Add(ref packet._refCount, 1);
            Debug.Assert(packet.IsActive, "SNIPacket _refcount must be 1 or a lifetime issue has occurred, trace with the #TRACE_HISTORY define");
#endif
            packet.Allocate(headerSize, dataSize);
            return packet;
        }

        public override void ReturnPacket(SniPacket packet)
        {
#if DEBUG
            Debug.Assert(packet != null, "releasing null SNIPacket");
            Debug.Assert(packet.IsActive, "SNIPacket _refcount must be 1 or a lifetime issue has occurred, trace with the #TRACE_HISTORY define");
            Debug.Assert(ReferenceEquals(packet._owner, this), "releasing SNIPacket that belongs to another physical handle");
            Debug.Assert(!packet.IsInvalid, "releasing already released SNIPacket");
#endif

            packet.Release();
#if DEBUG
            Interlocked.Add(ref packet._refCount, -1);
            packet._traceTag = null;
#if TRACE_HISTORY
            if (packet._history != null)
            {
                packet._history.Add(new SNIPacket.History { Action = SNIPacket.History.Direction.Return, Stack = GetStackParts(), RefCount = packet._refCount });
            }
#endif
            GC.SuppressFinalize(packet);
#endif
            _pool.Return(packet);
        }

#if DEBUG
        private string GetStackParts()
        {
            string[] parts = Environment.StackTrace.Split(new string[] { Environment.NewLine }, StringSplitOptions.None);
            List<string> take = new List<string>(7);
            for (int index = 3; take.Count < 7 && index < parts.Length; index++)
            {
                take.Add(parts[index]);
            }

            return string.Join(Environment.NewLine, take.ToArray());
        }
#endif
    }
}

#endif