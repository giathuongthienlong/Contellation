namespace Contellation.Genaral.QRCoder.Attributes
{
    [Obsolete("This attribute will be removed in a future version of QRCoder.")]
    [AttributeUsage(AttributeTargets.Field)]
    public class StringValueAttribute : Attribute
    {

        #region Properties

        public string StringValue { get; protected set; }

        #endregion

        public StringValueAttribute(string value)
        {
            StringValue = value;
        }
    }
}
