using System.Data;

namespace Contellation.General.Extensions.Server
{
    public static class SqlDbTypeExtensions
    {
#if NET9_0_OR_GREATER
        public const SqlDbType Json = SqlDbType.Json;
#else
#endif
#if NET10_0_OR_GREATER
        public const SqlDbType Vector = SqlDbType.Vector;
#else
        public const SqlDbType Vector = (SqlDbType)36;
#endif
    }
}
