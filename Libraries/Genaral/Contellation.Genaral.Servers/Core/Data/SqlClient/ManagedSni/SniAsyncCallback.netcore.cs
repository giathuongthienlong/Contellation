#if NET

namespace Core.Data.SqlClient.ManagedSni
{
    internal delegate void SniAsyncCallback(SniPacket packet, uint sniErrorCode);
}

#endif
