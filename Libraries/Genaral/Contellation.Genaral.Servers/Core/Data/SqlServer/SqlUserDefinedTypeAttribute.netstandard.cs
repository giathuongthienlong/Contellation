using System.Globalization;
using Contellation.Genaral.Enums.Server;

namespace Core.Data.SqlServer
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false, Inherited = true)]
    public sealed class SqlUserDefinedTypeAttribute : Attribute
    {
        private int maxByteSize;
        private bool isFixedLength;
        private bool isByteOrdered;
        private Format format;
        private string name;

        internal const int YukonMaxByteSizeValue = 8000;
        private string _validationMethodName = null;

        public SqlUserDefinedTypeAttribute(Format format)
        {
            switch (format)
            {
                case Format.Unknown:
                    throw new ArgumentOutOfRangeException(typeof(Format).Name, string.Format(Strings.ADP_NotSupportedEnumerationValue, typeof(Format).Name, ((int)format).ToString(), nameof(format)));
                case Format.Native:
                case Format.UserDefined:
                    this.format = format;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(typeof(Format).Name, string.Format(Strings.ADP_InvalidEnumerationValue, typeof(Format).Name, ((int)format).ToString(CultureInfo.InvariantCulture)));
            }
        }

        public int MaxByteSize
        {
            get
            {
                return maxByteSize;
            }
            set
            {
                if (value < -1)
                {
                    throw new ArgumentOutOfRangeException(value.ToString(), StringsHelper.GetString(Strings.SQLUDT_MaxByteSizeValue), nameof(MaxByteSize));
                }
                maxByteSize = value;
            }
        }

        public bool IsFixedLength
        {
            get { return isFixedLength; }
            set { isFixedLength = value; }
        }

        public bool IsByteOrdered
        {
            get { return isByteOrdered; }
            set { isByteOrdered = value; }
        }

        public Format Format => format;

        public string ValidationMethodName
        {
            get { return _validationMethodName; }
            set { _validationMethodName = value; }
        }

        public string Name
        {
            get { return name; }
            set { name = value; }
        }
    }
}
