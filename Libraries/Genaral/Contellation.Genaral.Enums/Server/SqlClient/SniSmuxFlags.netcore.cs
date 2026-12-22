#if NET

namespace Contellation.Genaral.Enums.Server
{
    [Flags]
    internal enum SniSmuxFlags
    {
        SMUX_SYN = 1,

        SMUX_ACK = 2,

        SMUX_FIN = 4,

        SMUX_DATA = 8
    }
}

#endif