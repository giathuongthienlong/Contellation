namespace Core.Data.SqlClient.Parser.Tokens
{
    internal sealed class TdsXmlTypeInfo
    {
        internal string Database;

        internal string Name;

        internal string OwningSchema;

        internal TdsXmlTypeInfo Clone()
        {
            return new TdsXmlTypeInfo
            {
                Database = Database,
                Name = Name,
                OwningSchema = OwningSchema
            };
        }
    }
}
