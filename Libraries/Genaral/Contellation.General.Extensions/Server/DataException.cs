using Contellation.Genaral.Servers.Server;
using System.Diagnostics;
using System.Text;

namespace Contellation.General.Extensions.Server
{
    internal static class ExceptionBuilder
    {

        private static void TraceException(string trace, Exception e)
        {
            Debug.Assert(e != null, "TraceException: null Exception");
            if (e != null)
            {
                SqlClientEventSource.Log.TryAdvancedTraceEvent(trace, e.Message);
                try
                {
                    SqlClientEventSource.Log.TryAdvancedTraceEvent("<comm.ADP.TraceException|ERR|ADV> Environment StackTrace = '{0}'", Environment.StackTrace);
                }
                catch (System.Security.SecurityException)
                {
                    // if you don't have permission - you don't get the stack trace
                }
            }
        }

        internal static void TraceExceptionAsReturnValue(Exception e)
        {
            TraceException("<comm.ADP.TraceException|ERR|THROW> Message='{0}'", e);
        }

        internal static ArgumentException _Argument(string error)
        {
            ArgumentException e = new ArgumentException(error);
            ExceptionBuilder.TraceExceptionAsReturnValue(e);
            return e;
        }

        internal static Exception InvalidOffsetLength()
        {
            return _Argument(StringsHelper.GetString(Strings.Data_InvalidOffsetLength));
        }
    }
}
