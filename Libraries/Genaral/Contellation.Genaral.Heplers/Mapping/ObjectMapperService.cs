// Thêm mới: Lớp dịch vụ chuyển tiếp mọi thao tác sang ObjectMapper để chỉ có một nơi chứa logic ánh xạ.
using System.Collections;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace Contellation.Genaral.Heplers
{
    /// <summary>
    /// Cài đặt <see cref="In_ObjectMapper"/> bằng cách chuyển tiếp sang <see cref="ObjectMapper"/>.
    /// Không giữ trạng thái riêng nên dùng an toàn trên nhiều luồng và đăng ký Singleton trong DI.
    /// </summary>
    /// <example>
    /// <code>
    /// In_ObjectMapper mapper = ObjectMapperService.Default;
    /// var employee = mapper.MapObjectToClass&lt;Employee&gt;(request);
    /// </code>
    /// </example>
    public sealed class ObjectMapperService : In_ObjectMapper
    {
        // Thêm mới: Thể hiện dùng chung cho nơi không dùng DI, tránh tạo nhiều đối tượng không cần thiết.
        /// <summary>Thể hiện dùng chung của dịch vụ ánh xạ.</summary>
        public static ObjectMapperService Default { get; } = new ObjectMapperService();

        // Thêm mới: Constructor public không tham số để container DI tự tạo dịch vụ.
        /// <summary>Khởi tạo dịch vụ ánh xạ đối tượng.</summary>
        public ObjectMapperService()
        {
        }

        // Thêm mới: Chuyển tiếp sang API tĩnh để kết quả của dịch vụ luôn giống ObjectMapper.
        /// <inheritdoc />
        public T MapObjectToClass<T>(object? source) where T : new()
            => ObjectMapper.MapObjectToClass<T>(source);

        // Thêm mới: Chuyển tiếp sang API tĩnh để kết quả của dịch vụ luôn giống ObjectMapper.
        /// <inheritdoc />
        public object MapObjectToClass(object? source, Type targetType)
            => ObjectMapper.MapObjectToClass(source, targetType);

        // Thêm mới: Chuyển tiếp sang API tĩnh để kết quả của dịch vụ luôn giống ObjectMapper.
        /// <inheritdoc />
        public List<T> MapObjectsToList<T>(IEnumerable? source) where T : new()
            => ObjectMapper.MapObjectsToList<T>(source);

        // Thêm mới: Chuyển tiếp sang API tĩnh để kết quả của dịch vụ luôn giống ObjectMapper.
        /// <inheritdoc />
        public List<T> MapObjectsToList<T>(DataTable source) where T : new()
            => ObjectMapper.MapObjectsToList<T>(source);

        // Thêm mới: Chuyển tiếp sang API tĩnh để kết quả của dịch vụ luôn giống ObjectMapper.
        /// <inheritdoc />
        public List<T> MapObjectsToList<T>(IDataReader source) where T : new()
            => ObjectMapper.MapObjectsToList<T>(source);

        // Thêm mới: Chuyển tiếp sang API tĩnh để kết quả của dịch vụ luôn giống ObjectMapper.
        /// <inheritdoc />
        public List<T> MapObjectsToList<T>(System.Data.Common.DbDataReader source) where T : new()
            => ObjectMapper.MapObjectsToList<T>(source);

        // Thêm mới: Chuyển tiếp sang API tĩnh để kết quả của dịch vụ luôn giống ObjectMapper.
        /// <inheritdoc />
        public List<T> MapObjectsToList<T>(string source) where T : new()
            => ObjectMapper.MapObjectsToList<T>(source);

        // Thêm mới: Chuyển tiếp sang API tĩnh để kết quả của dịch vụ luôn giống ObjectMapper.
        /// <inheritdoc />
        public List<T> MapObjectsToList<T>(JsonElement source) where T : new()
            => ObjectMapper.MapObjectsToList<T>(source);

        // Thêm mới: Chuyển tiếp sang API tĩnh để kết quả của dịch vụ luôn giống ObjectMapper.
        /// <inheritdoc />
        public bool TryMapObjectToClass<T>(object? source, [MaybeNullWhen(false)] out T result, out string? error) where T : new()
            => ObjectMapper.TryMapObjectToClass<T>(source, out result, out error);

        // Thêm mới: Chuyển tiếp sang API tĩnh để kết quả của dịch vụ luôn giống ObjectMapper.
        /// <inheritdoc />
        public TInterface MapObjectToClass<TInterface, TClass>(object? source) where TClass : class, TInterface, new()
            => ObjectMapper.MapObjectToClass<TInterface, TClass>(source);

        // Thêm mới: Chuyển tiếp sang API tĩnh để kết quả của dịch vụ luôn giống ObjectMapper.
        /// <inheritdoc />
        public List<TInterface> MapObjectsToList<TInterface, TClass>(IEnumerable? source) where TClass : class, TInterface, new()
            => ObjectMapper.MapObjectsToList<TInterface, TClass>(source);

        // Thêm mới: Chuyển tiếp sang API tĩnh để kết quả của dịch vụ luôn giống ObjectMapper.
        /// <inheritdoc />
        public List<TInterface> MapObjectsToList<TInterface, TClass>(DataTable source) where TClass : class, TInterface, new()
            => ObjectMapper.MapObjectsToList<TInterface, TClass>(source);

        // Thêm mới: Chuyển tiếp sang API tĩnh để kết quả của dịch vụ luôn giống ObjectMapper.
        /// <inheritdoc />
        public bool TryMapObjectToClass<TInterface, TClass>(object? source, [MaybeNullWhen(false)] out TInterface? result, out string? error) where TClass : class, TInterface, new()
            => ObjectMapper.TryMapObjectToClass<TInterface, TClass>(source, out result, out error);
    }
}
