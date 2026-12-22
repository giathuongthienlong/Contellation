using System.Diagnostics.CodeAnalysis;

namespace Core.Data.SqlClient.Parser.Tokens
{
    internal sealed class TdsUdtTypeInfo
    {
        internal string AssemblyQualifiedName;

        internal string DatabaseName;

        internal string SchemaName;

        internal string TypeName;

#if NET
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
#endif
        internal Type Type { get; set; }

        internal TdsUdtTypeInfo Clone()
        {
            return new TdsUdtTypeInfo
            {
                AssemblyQualifiedName = AssemblyQualifiedName,
                DatabaseName = DatabaseName,
                SchemaName = SchemaName,
                Type = Type,
                TypeName = TypeName
            };
        }
    }
}
