using Contellation.Genaral.Enums.Server;
using Contellation.Genaral.Structs.Servers;
using Core.Data.SqlClient.Parser;
using Interop.Windows.Sni;
using System.Runtime.InteropServices;

namespace Core.Data.SqlClient.NativeSni
{
    internal sealed class SNIHandle : SafeHandle
    {
        private readonly uint _status = TdsEnums.SNI_UNINITIALIZED;
        private readonly bool _fSync = false;

        // creates a physical connection
        internal SNIHandle(
            ConsumerInfo myInfo,
            string serverName,
            ref string spn,
            int timeout,
            out byte[] instanceName,
            bool flushCache,
            bool fSync,
            bool fParallel,
#if NETFRAMEWORK
            TransparentNetworkResolutionState transparentNetworkResolutionState,
            int totalTimeout,
#endif
            SqlConnectionIPAddressPreference ipPreference,
            SQLDNSInfo cachedDNSInfo,
            string hostNameInCertificate)
            : base(IntPtr.Zero, true)
        {
            _fSync = fSync;
            instanceName = new byte[256];

#if NETFRAMEWORK
            int transparentNetworkResolutionStateNo = (int)transparentNetworkResolutionState;
            _status = SniNativeWrapper.SniOpenSyncEx(
                myInfo,
                serverName,
                ref base.handle,
                ref spn,
                instanceName,
                flushCache,
                fSync,
                timeout,
                fParallel,
                transparentNetworkResolutionStateNo,
                totalTimeout,
                ipPreference,
                cachedDNSInfo,
                hostNameInCertificate);
#else
            _status = SniNativeWrapper.SniOpenSyncEx(
                myInfo,
                serverName,
                ref base.handle,
                ref spn,
                instanceName,
                flushCache,
                fSync,
                timeout,
                fParallel,
                ipPreference,
                cachedDNSInfo,
                hostNameInCertificate);
#endif
        }

        // constructs SNI Handle for MARS session
        internal SNIHandle(ConsumerInfo myInfo, SNIHandle parent, SqlConnectionIPAddressPreference ipPreference, SQLDNSInfo cachedDNSInfo) : base(IntPtr.Zero, true)
        {
            try
            { }
            finally
            {
                _status = SniNativeWrapper.SniOpenMarsSession(myInfo, parent, ref base.handle, parent._fSync, ipPreference, cachedDNSInfo);
            }
        }

        public override bool IsInvalid
        {
            get
            {
                return (IntPtr.Zero == base.handle);
            }
        }

        protected override bool ReleaseHandle()
        {
            IntPtr ptr = base.handle;
            base.handle = IntPtr.Zero;
            if (IntPtr.Zero != ptr)
            {
                if (0 != SniNativeWrapper.SniClose(ptr))
                {
                    return false;   // SNIClose should never fail.
                }
            }
            return true;
        }

        internal uint Status
        {
            get
            {
                return _status;
            }
        }
    }
}
