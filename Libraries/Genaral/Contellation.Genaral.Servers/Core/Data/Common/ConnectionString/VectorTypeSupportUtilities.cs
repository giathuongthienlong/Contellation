using Contellation.Genaral.Enums.Server;
using Core.Data.SqlClient.Parser;
using System.Diagnostics;

#nullable enable

namespace Core.Data.Common.ConnectionString
{
    internal static class VectorTypeSupportUtilities
    {
#if DEBUG
        static VectorTypeSupportUtilities()
        {
            Debug.Assert(Enum.GetNames(typeof(SqlVectorTypeSupport)).Length == 3,
                "SqlVectorTypeSupport enum has changed, update needed");
        }
#endif

        internal static bool TryConvertToVectorTypeSupport(string value, out SqlVectorTypeSupport result)
        {
            if (Enum.TryParse(value, ignoreCase: true, out result)
                && IsValidVectorTypeSupportValue(result)
                && StringComparer.OrdinalIgnoreCase.Equals(value, VectorTypeSupportToString(result)))
            {
                return true;
            }

            result = DbConnectionStringDefaults.VectorTypeSupport;
            return false;
        }

        internal static bool IsValidVectorTypeSupportValue(SqlVectorTypeSupport value) =>
            value is SqlVectorTypeSupport.Off or SqlVectorTypeSupport.V1 or SqlVectorTypeSupport.V2;

        internal static string VectorTypeSupportToString(SqlVectorTypeSupport value) =>
            value switch
            {
                SqlVectorTypeSupport.Off => nameof(SqlVectorTypeSupport.Off),
                SqlVectorTypeSupport.V1 => nameof(SqlVectorTypeSupport.V1),
                SqlVectorTypeSupport.V2 => nameof(SqlVectorTypeSupport.V2),
                _ => throw InvalidVectorTypeSupportValue(value),
            };

        internal static SqlVectorTypeSupport ConvertToVectorTypeSupport(string keyword, object value)
        {
            if (value is string sValue)
            {
                return TryConvertToVectorTypeSupport(sValue.Trim(), out SqlVectorTypeSupport result)
                    ? result
                    : throw ADP.InvalidConnectionOptionValue(keyword);
            }

            SqlVectorTypeSupport eValue;
            if (value is SqlVectorTypeSupport support)
            {
                eValue = support;
            }
            else if (value.GetType().IsEnum || value is float || value is double)
            {
                throw ADP.ConvertFailed(value.GetType(), typeof(SqlVectorTypeSupport), null);
            }
            else
            {
                try
                {
                    eValue = (SqlVectorTypeSupport)Enum.ToObject(typeof(SqlVectorTypeSupport), value);
                }
                catch (ArgumentException e)
                {
                    throw ADP.ConvertFailed(value.GetType(), typeof(SqlVectorTypeSupport), e);
                }
            }

            if (IsValidVectorTypeSupportValue(eValue))
            {
                return eValue;
            }

            throw ADP.InvalidEnumerationValue(typeof(SqlVectorTypeSupport), (int)eValue);
        }

        internal static byte ToFeatureExtensionVersion(SqlVectorTypeSupport value) =>
            value switch
            {
                SqlVectorTypeSupport.Off => TdsEnums.VECTOR_VERSION_NOT_SUPPORTED,
                SqlVectorTypeSupport.V1 => TdsEnums.VECTOR_VERSION_FLOAT32,
                SqlVectorTypeSupport.V2 => TdsEnums.VECTOR_VERSION_FLOAT16,
                _ => throw InvalidVectorTypeSupportValue(value),
            };

        private static ArgumentOutOfRangeException InvalidVectorTypeSupportValue(
            SqlVectorTypeSupport value)
        {
            Debug.Fail("Invalid vector type support value.");
            return ADP.InvalidEnumerationValue(typeof(SqlVectorTypeSupport), (int)value);
        }
    }
}
