using System.Text.Json.Serialization;

namespace Core.Data.SqlClient
{
    [JsonSerializable(typeof(float[]))]
    [JsonSerializable(typeof(ReadOnlyMemory<float>))]
    [JsonSerializable(typeof(List<byte>))]
    internal sealed partial class SqlClientJsonSerializerContext : JsonSerializerContext { }
}
