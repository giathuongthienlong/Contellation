
#if NETFRAMEWORK

using System.Data;
using System.Diagnostics;

namespace Core.Data.Common
{
    internal static partial class ADP
    {
        #region Constants

        internal const float FailoverTimeoutStepForTnir = 0.125F;

        /// <summary>
        /// The first login attempt in Transparent network IP Resolution.
        /// </summary>
        internal const int MinimumTimeoutForTnirMs = 500;

        #endregion

        #region Utility Methods

        internal static void CheckArgumentLength(string value, string parameterName)
        {
            CheckArgumentNull(value, parameterName);
            if (value.Length == 0)
            {
                throw Argument(StringsHelper.GetString(Strings.ADP_EmptyString, parameterName));
            }
        }

        #endregion

        #region Exception Throwing Methods (sorted by users)

        #region DbConnectionOptions, DataAccess

        internal static ArgumentException InvalidKeyname(string parameterName) =>
            Argument(StringsHelper.GetString(Strings.ADP_InvalidKey), parameterName);

        internal static Exception InvalidMixedUsageOfAccessTokenAndCredential() =>
            InvalidOperation(StringsHelper.GetString(Strings.ADP_InvalidMixedUsageOfAccessTokenAndCredential));

        internal static ArgumentException InvalidValue(string parameterName) =>
            Argument(StringsHelper.GetString(Strings.ADP_InvalidValue), parameterName);

        #endregion

        // DBDataPermissionAttribute.KeyRestrictionBehavior
        internal static ArgumentOutOfRangeException InvalidKeyRestrictionBehavior(KeyRestrictionBehavior value)
        {
            // @TODO: Use a one line debug assert?
#if DEBUG
            switch (value)
            {
                case KeyRestrictionBehavior.PreventUsage:
                case KeyRestrictionBehavior.AllowOnly:
                    Debug.Assert(false, "valid KeyRestrictionBehavior " + value.ToString());
                    break;
            }
#endif

            return InvalidEnumerationValue(typeof(KeyRestrictionBehavior), (int)value);
        }

        #region DbDataPermission, DataAccess

        internal static Exception InvalidXMLBadVersion() =>
            Argument(StringsHelper.GetString(Strings.ADP_InvalidXMLBadVersion));

        internal static Exception NotAPermissionElement() =>
            Argument(StringsHelper.GetString(Strings.ADP_NotAPermissionElement));

        internal static Exception PermissionTypeMismatch() =>
            Argument(StringsHelper.GetString(Strings.ADP_PermissionTypeMismatch));

        #endregion

        // SNI
        internal static PlatformNotSupportedException SNIPlatformNotSupported(string platform) =>
            new(StringsHelper.GetString(Strings.SNI_PlatformNotSupportedNetFx, platform));

        #endregion
    }
}

#endif
