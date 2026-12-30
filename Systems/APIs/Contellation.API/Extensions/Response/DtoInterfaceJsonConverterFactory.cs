// Thêm mới: Bộ chuyển đổi JSON thuần .NET BCL để tuần tự hóa đầy đủ thuộc tính kế thừa của các interface DTO.Interfaces.* trên .NET 6 (khắc phục lỗi System.Text.Json 6.0 bỏ qua thuộc tính của base interface như DisplayName và EmploymentStatus trong In_EmployeeCore).
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Contellation.API.Extensions.Response
{
    /// <summary>
    /// Tuần tự hóa mọi interface thuộc <c>DTO.Interfaces</c> theo kiểu thực thể cụ thể lúc chạy,
    /// đảm bảo giữ nguyên toàn bộ thuộc tính kế thừa từ interface cha trên .NET 6/8/10.
    /// </summary>
    public sealed class DtoInterfaceJsonConverterFactory : JsonConverterFactory
    {
        /// <inheritdoc />
        public override bool CanConvert(Type typeToConvert)
            => typeToConvert.IsInterface
               && typeToConvert.Namespace is not null
               && typeToConvert.Namespace.StartsWith("DTO.Interfaces", StringComparison.Ordinal);

        /// <inheritdoc />
        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        {
            Type converterType = typeof(DtoInterfaceJsonConverter<>).MakeGenericType(typeToConvert);
            return (JsonConverter)Activator.CreateInstance(converterType)!;
        }

        private sealed class DtoInterfaceJsonConverter<TInterface> : JsonConverter<TInterface>
        {
            public override TInterface? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
                => throw new NotSupportedException($"Không hỗ trợ giải tuần tự trực tiếp vào interface '{typeof(TInterface).Name}'. Hãy dùng ApiRequestMapper.");

            public override void Write(Utf8JsonWriter writer, TInterface value, JsonSerializerOptions options)
            {
                if (value is null)
                {
                    writer.WriteNullValue();
                    return;
                }

                // Tuần tự hóa bằng kiểu lớp thực thể cụ thể (En_*) để bao gồm mọi thuộc tính kế thừa trên .NET 6.
                JsonSerializer.Serialize(writer, value, value.GetType(), options);
            }
        }
    }
}
