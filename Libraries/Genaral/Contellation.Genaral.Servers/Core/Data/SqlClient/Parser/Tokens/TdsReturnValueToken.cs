namespace Core.Data.SqlClient.Parser.Tokens
{
    internal sealed class TdsReturnValueToken : TdsTypeInfo
    {
        /// <summary>
        /// Gets or sets the name of the parameter associated with a returned value.
        /// </summary>
        // @TODO: This cannot be an auto property yet because this value is set via an out parameter in TryReadString.
        internal string parameter;

        /// <summary>
        /// Constructs a new instance of TdsReturnValueToken with the value initialized to a new
        /// <see cref="SqlBuffer"/> instance.
        /// </summary>
        internal TdsReturnValueToken() : base()
        {
            Value = new SqlBuffer();
        }

        /// <summary>
        /// Gets the value associated with the return parameter token.
        /// </summary>
        internal SqlBuffer Value { get; }
    }
}
