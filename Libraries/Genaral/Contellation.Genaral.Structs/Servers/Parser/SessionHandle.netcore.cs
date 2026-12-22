#if NET
using Core.Data.SqlClient.ManagedSni;
using Core.Data.SqlClient.NativeSni;

namespace Contellation.Genaral.Structs.Servers.Parser
{
    internal readonly ref struct SessionHandle
    {
        public const int NativeHandleType = 1;
        public const int ManagedHandleType = 2;

        // @TODO: Make auto-properties
        public readonly SniHandle ManagedHandle;
        public readonly SNIHandle NativeHandle;
        public readonly int Type;

        public SessionHandle(SniHandle managedHandle, SNIHandle nativeHandle, int type)
        {
            Type = type;
            ManagedHandle = managedHandle;
            NativeHandle = nativeHandle;
        }

        public bool IsNull => (Type == NativeHandleType) ? NativeHandle is null : ManagedHandle is null;

        public static SessionHandle FromManagedSession(SniHandle managedSessionHandle) =>
            new SessionHandle(managedSessionHandle, nativeHandle: null, ManagedHandleType);

        public static SessionHandle FromNativeHandle(SNIHandle nativeSessionHandle) =>
            new SessionHandle(managedHandle: null, nativeSessionHandle, NativeHandleType);
    }
}

#endif