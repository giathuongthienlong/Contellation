using Contellation.Genaral.Enums.Server;
using Core.Data.SqlClient;
using System.Diagnostics;

namespace Core.Data.Common.ConnectionString
{
    internal static class AttestationProtocolUtilities
    {
        internal static bool TryConvertToAttestationProtocol(string value, out SqlConnectionAttestationProtocol result)
        {
            if (StringComparer.InvariantCultureIgnoreCase.Equals(value, nameof(SqlConnectionAttestationProtocol.HGS)))
            {
                result = SqlConnectionAttestationProtocol.HGS;
                return true;
            }
            else if (StringComparer.InvariantCultureIgnoreCase.Equals(value, nameof(SqlConnectionAttestationProtocol.AAS)))
            {
                result = SqlConnectionAttestationProtocol.AAS;
                return true;
            }
            else if (StringComparer.InvariantCultureIgnoreCase.Equals(value, nameof(SqlConnectionAttestationProtocol.None)))
            {
                result = SqlConnectionAttestationProtocol.None;
                return true;
            }
            else
            {
                result = DbConnectionStringDefaults.AttestationProtocol;
                return false;
            }
        }

        internal static bool IsValidAttestationProtocol(SqlConnectionAttestationProtocol value)
        {
            Debug.Assert(Enum.GetNames(typeof(SqlConnectionAttestationProtocol)).Length == 4, "SqlConnectionAttestationProtocol enum has changed, update needed");
            return value == SqlConnectionAttestationProtocol.NotSpecified
                || value == SqlConnectionAttestationProtocol.HGS
                || value == SqlConnectionAttestationProtocol.AAS
                || value == SqlConnectionAttestationProtocol.None;
        }

        internal static string AttestationProtocolToString(SqlConnectionAttestationProtocol value)
        {
            Debug.Assert(IsValidAttestationProtocol(value), "value is not a valid attestation protocol");

            return value switch
            {
                SqlConnectionAttestationProtocol.AAS => nameof(SqlConnectionAttestationProtocol.AAS),
                SqlConnectionAttestationProtocol.HGS => nameof(SqlConnectionAttestationProtocol.HGS),
                SqlConnectionAttestationProtocol.None => nameof(SqlConnectionAttestationProtocol.None),
                _ => null
            };
        }

        internal static SqlConnectionAttestationProtocol ConvertToAttestationProtocol(string keyword, object value)
        {
            if (value == null)
            {
                return DbConnectionStringDefaults.AttestationProtocol;
            }

            if (value is string sValue)
            {
                sValue = sValue.Trim();
                if (TryConvertToAttestationProtocol(sValue, out SqlConnectionAttestationProtocol result))
                {
                    return result;
                }

                throw ADP.InvalidConnectionOptionValue(keyword);
            }
            else
            {
                SqlConnectionAttestationProtocol eValue;

                if (value is SqlConnectionAttestationProtocol protocol)
                {
                    eValue = protocol;
                }
                else if (value.GetType().IsEnum)
                {
                    throw ADP.ConvertFailed(value.GetType(), typeof(SqlConnectionAttestationProtocol), null);
                }
                else
                {
                    try
                    {
                        eValue = (SqlConnectionAttestationProtocol)Enum.ToObject(typeof(SqlConnectionAttestationProtocol), value);
                    }
                    catch (ArgumentException e)
                    {
                        throw ADP.ConvertFailed(value.GetType(), typeof(SqlConnectionAttestationProtocol), e);
                    }
                }

                if (IsValidAttestationProtocol(eValue))
                {
                    return eValue;
                }
                else
                {
                    throw ADP.InvalidEnumerationValue(typeof(SqlConnectionAttestationProtocol), (int)eValue);
                }
            }
        }

        internal static SqlConnectionEncryptOption ConvertToSqlConnectionEncryptOption(string keyword, object value)
        {
            if (value is null)
            {
                return DbConnectionStringDefaults.Encrypt;
            }
            else if (value is SqlConnectionEncryptOption eValue)
            {
                return eValue;
            }
            else if (value is string sValue)
            {
                return SqlConnectionEncryptOption.Parse(sValue);
            }
            else if (value is bool bValue)
            {
                return SqlConnectionEncryptOption.Parse(bValue);
            }

            throw ADP.InvalidConnectionOptionValue(keyword);
        }
    }
}
