using System.Globalization;
using Contellation.Genaral.Enums.Server;

namespace Core.Data.SqlServer
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false, Inherited = false)]
    public sealed class SqlUserDefinedAggregateAttribute : Attribute
    {
        private int maxByteSize;
        private bool isInvariantToDup;
        private bool isInvariantToNulls;
        private bool isInvariantToOrder = true;
        private bool isNullIfEmpty;
        private Format format;
        private string name;

        public const int MaxByteSizeValue = 8000;

        public SqlUserDefinedAggregateAttribute(Format format)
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
                if (value < -1 || value > MaxByteSizeValue)
                {
                    throw new ArgumentOutOfRangeException(nameof(MaxByteSize), value.ToString(), StringsHelper.GetString(Strings.SQLUDT_MaxByteSizeValue));
                }
                maxByteSize = value;
            }
        }

        public bool IsInvariantToDuplicates
        {
            get { return isInvariantToDup; }
            set { isInvariantToDup = value; }
        }

        public bool IsInvariantToNulls
        {
            get { return isInvariantToNulls; }
            set { isInvariantToNulls = value; }
        }

        public bool IsInvariantToOrder
        {
            get { return isInvariantToOrder; }
            set { isInvariantToOrder = value; }
        }

        public bool IsNullIfEmpty
        {
            get { return isNullIfEmpty; }
            set { isNullIfEmpty = value; }
        }

        public Format Format => format;

        public string Name
        {
            get { return name; }
            set { name = value; }
        }
    }
}
