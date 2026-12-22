using Contellation.Genaral.Servers.Core.SqlClient.NativeSni;
#if NETFRAMEWORK
namespace Contellation.Genaral.Structs.Servers.Parser
{
    internal readonly ref struct SessionHandle
    {
        // @TODO: Make internal, auto-property
        public readonly SNIHandle NativeHandle;

        public SessionHandle(SNIHandle nativeHandle)
        {
            NativeHandle = nativeHandle;
        }

        public bool IsNull
        {
            get => NativeHandle is null;
        }

        public static SessionHandle FromNativeHandle(SNIHandle nativeSessionHandle) =>
            new SessionHandle(nativeSessionHandle);
    }
}

#endif