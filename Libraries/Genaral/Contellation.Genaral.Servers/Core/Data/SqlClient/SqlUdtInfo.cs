using Contellation.Genaral.Enums.Server;
using Core.Data.Common;
using Core.Data.SqlServer;

namespace Core.Data.SqlClient
{
    internal class SqlUdtInfo
    {
        internal readonly Format SerializationFormat;
        internal readonly int MaxByteSize;

        private SqlUdtInfo(SqlUserDefinedTypeAttribute attr)
        {
            SerializationFormat = attr.Format;
            MaxByteSize = attr.MaxByteSize;
        }

        internal static SqlUdtInfo GetFromType(Type target)
        {
            SqlUdtInfo udtAttr = TryGetFromType(target);
            if (udtAttr == null)
            {
                throw ADP.CreateInvalidUdtException(target, nameof(System.Strings.SqlUdtReason_NoUdtAttribute));
            }
            return udtAttr;
        }

        [ThreadStatic]
        private static Dictionary<Type, SqlUdtInfo> s_types2UdtInfo;

        internal static SqlUdtInfo TryGetFromType(Type target)
        {
            if (s_types2UdtInfo == null)
            {
                s_types2UdtInfo = new Dictionary<Type, SqlUdtInfo>();
            }

            if (!s_types2UdtInfo.TryGetValue(target, out SqlUdtInfo udtAttr))
            {
                object[] attr = target.GetCustomAttributes(typeof(SqlUserDefinedTypeAttribute), false);
                if (attr != null && attr.Length == 1)
                {
                    udtAttr = new SqlUdtInfo((SqlUserDefinedTypeAttribute)attr[0]);
                }
                s_types2UdtInfo.Add(target, udtAttr);
            }
            return udtAttr;
        }
    }
}
