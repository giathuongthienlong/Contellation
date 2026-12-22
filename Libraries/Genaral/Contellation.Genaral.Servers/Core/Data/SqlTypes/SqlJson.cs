using System.Data.SqlTypes;
#if NET
using System.Diagnostics.CodeAnalysis;
#endif
using System.Text.Json;

#nullable enable

namespace Core.Data.SqlTypes
{
    public class SqlJson : INullable
    {
        private readonly string? _jsonString = null;

        public SqlJson() { }

#if NET
        public SqlJson([StringSyntax(StringSyntaxAttribute.Json)] string? jsonString)
#else
        public SqlJson(string? jsonString)
#endif
        {
            if (jsonString == null)
            {
                return;
            }

            JsonDocument.Parse(jsonString).Dispose();

            _jsonString = jsonString;
        }

        public SqlJson(JsonDocument? jsonDoc)
        {
            if (jsonDoc == null)
            {
                return;
            }

            // Save the serialized JSON string from the document, or throw.
            _jsonString = jsonDoc.RootElement.GetRawText();
        }

        public bool IsNull => _jsonString is null;

        public static SqlJson Null => new();

        public string Value
        {
            get
            {
                if (IsNull)
                {
                    throw new SqlNullValueException();
                }

                return _jsonString!;
            }
        }

        public override string? ToString()
        {
            return _jsonString;
        }
    }
}
