using Contellation.Genaral.Servers.Data.Common;
using System.Runtime.Serialization;

namespace Contellation.General.Extensions.Server
{
    [Serializable]
    [System.Runtime.CompilerServices.TypeForwardedFrom("System.Data, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089")]
    public sealed class OperationAbortedException : SystemException
    {
        private OperationAbortedException(string message, Exception innerException) : base(message, innerException)
        {
            HResult = unchecked((int)0x80131936);
        }

#if NET
        [Obsolete]
#endif
        private OperationAbortedException(SerializationInfo info, StreamingContext context) : base(info, context)
        {
        }

        internal static OperationAbortedException Aborted(Exception inner)
        {
            OperationAbortedException e;
            if (inner == null)
            {
                e = new OperationAbortedException(Strings.ADP_OperationAborted, null);
            }
            else
            {
                e = new OperationAbortedException(Strings.ADP_OperationAbortedExceptionMessage, inner);
            }
            ADP.TraceExceptionAsReturnValue(e);
            return e;
        }
    }
}
