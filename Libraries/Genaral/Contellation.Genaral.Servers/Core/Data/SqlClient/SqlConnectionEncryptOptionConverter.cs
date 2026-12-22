using Core.Data.Common;
using System.ComponentModel;
using System.Globalization;

namespace Core.Data.SqlClient
{
    internal class SqlConnectionEncryptOptionConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
        {
            if (sourceType == typeof(string))
            {
                return true;
            }
            return base.CanConvertFrom(context, sourceType);
        }

        // Overrides the CanConvertTo method of TypeConverter.
        public override bool CanConvertTo(ITypeDescriptorContext context, Type sourceType)
        {
            if (sourceType == typeof(string))
            {
                return true;
            }
            return base.CanConvertTo(context, sourceType);
        }

        // Overrides the ConvertFrom method of TypeConverter.
        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            if (value is string s)
            {
                return SqlConnectionEncryptOption.Parse(s);
            }
            throw ADP.ConvertFailed(value.GetType(), typeof(SqlConnectionEncryptOption), null);
        }

        // Overrides the ConvertTo method of TypeConverter.
        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (destinationType == typeof(string))
            {
                return base.ConvertTo(context, culture, value, destinationType);
            }
            throw ADP.ConvertFailed(value.GetType(), typeof(SqlConnectionEncryptOption), null);
        }
    }
}
