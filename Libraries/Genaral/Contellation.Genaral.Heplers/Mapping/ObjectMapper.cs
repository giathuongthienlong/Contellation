// Thêm mới: Bộ ánh xạ tổng quát thuần .NET BCL để chuyển nhiều nguồn dữ liệu (POCO, dictionary, DataRow, JSON...) sang kiểu T.
using System.Collections;
using System.Collections.Concurrent;
using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace Contellation.Genaral.Heplers
{
    /// <summary>
    /// Chuyển một đối tượng, dictionary, dòng dữ liệu SQL hoặc JSON sang một kiểu đích
    /// bằng cách khớp tên thuộc tính không phân biệt hoa/thường.
    /// </summary>
    /// <example>
    /// <code>
    /// var employee = ObjectMapper.MapObjectToClass&lt;Employee&gt;(new { Id = "NV01", DisplayName = "An" });
    /// List&lt;Employee&gt; employees = ObjectMapper.MapObjectsToList&lt;Employee&gt;(dataTable);
    /// </code>
    /// </example>
    public static class ObjectMapper
    {
        private const int MaxDepth = 64;
        private static readonly ConcurrentDictionary<Type, TypeMetadata> _metadataCache = new();

        /// <summary>Chuyển đối tượng nguồn sang kiểu <typeparamref name="T"/>.</summary>
        /// <typeparam name="T">Kiểu đích có constructor không tham số.</typeparam>
        /// <param name="source">POCO, anonymous object, dictionary, DataRow, IDataRecord, JsonElement hoặc chuỗi JSON.</param>
        /// <returns>Đối tượng kiểu <typeparamref name="T"/>; nếu nguồn đã là <typeparamref name="T"/> thì trả về chính nguồn.</returns>
        public static T MapObjectToClass<T>(object? source) where T : new()
            => (T)MapObjectToClass(source, typeof(T));

        /// <summary>Chuyển đối tượng nguồn sang kiểu đích xác định trong lúc chạy.</summary>
        /// <param name="source">Dữ liệu nguồn.</param>
        /// <param name="targetType">Kiểu đích.</param>
        /// <returns>Đối tượng thuộc <paramref name="targetType"/>.</returns>
        public static object MapObjectToClass(object? source, Type targetType)
        {
            if (targetType is null) throw new ArgumentNullException(nameof(targetType));
            if (IsNull(source))
                throw new ArgumentNullException(nameof(source), "Đối tượng nguồn không được null hoặc DBNull.");

            try
            {
                var context = new MappingContext();
                object? result;
                if (source is string json && targetType != typeof(string) && targetType != typeof(object))
                {
                    // Thêm mới: Chỉ phân tích JSON khi đích không phải chuỗi; nhân bản dữ liệu trước khi giải phóng JsonDocument.
                    using JsonDocument document = JsonDocument.Parse(json);
                    result = ConvertValue(document.RootElement.Clone(), targetType, context, targetType.Name, 0);
                }
                else
                {
                    result = ConvertValue(source, targetType, context, targetType.Name, 0);
                }

                return result ?? throw new InvalidCastException($"Không thể chuyển giá trị null sang kiểu '{targetType.Name}'.");
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                if (ex is ObjectMappingException) throw;
                throw new ObjectMappingException(
                    $"Không thể chuyển dữ liệu từ kiểu '{source!.GetType().Name}' sang '{targetType.Name}': {GetInnerMessage(ex)}", ex);
            }
        }

        /// <summary>Chuyển một tập dữ liệu sang danh sách <typeparamref name="T"/>.</summary>
        /// <typeparam name="T">Kiểu của từng phần tử đích.</typeparam>
        /// <param name="source">Tập dữ liệu; có thể là mảng JSON dưới dạng JsonElement.</param>
        /// <returns>Danh sách các đối tượng đã chuyển.</returns>
        public static List<T> MapObjectsToList<T>(IEnumerable? source) where T : new()
        {
            if (source is null) throw new ArgumentNullException(nameof(source), "Danh sách nguồn không được null.");
            // Thêm mới: Nếu reader được truyền qua kiểu IEnumerable, vẫn đọc từng dòng dữ liệu thay vì đọc các phần tử không mong muốn.
            if (source is IDataReader dataReader)
                return MapObjectsToList<T>(dataReader);

            if (source is string)
                throw new ArgumentException("Hãy dùng overload nhận chuỗi JSON để chuyển chuỗi JSON.", nameof(source));

            var result = new List<T>();
            int index = 0;
            foreach (object? item in source)
            {
                try
                {
                    result.Add(MapObjectToClass<T>(item));
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    throw new ObjectMappingException($"Không thể chuyển phần tử thứ {index} của danh sách sang '{typeof(T).Name}': {ex.Message}", ex);
                }
                index++;
            }
            return result;
        }

        /// <summary>Chuyển toàn bộ dòng của <see cref="DataTable"/> sang danh sách <typeparamref name="T"/>.</summary>
        /// <param name="source">Bảng dữ liệu nguồn.</param>
        /// <returns>Danh sách kết quả.</returns>
        public static List<T> MapObjectsToList<T>(DataTable source) where T : new()
        {
            if (source is null) throw new ArgumentNullException(nameof(source));
            return MapObjectsToList<T>(source.Rows.Cast<DataRow>());
        }

        /// <summary>Đọc lần lượt <see cref="IDataReader"/> đến hết và chuyển sang danh sách; không đóng reader của bên gọi.</summary>
        /// <param name="source">Reader dữ liệu.</param>
        /// <returns>Danh sách kết quả.</returns>
        public static List<T> MapObjectsToList<T>(IDataReader source) where T : new()
        {
            if (source is null) throw new ArgumentNullException(nameof(source));
            var result = new List<T>();
            while (source.Read()) result.Add(MapObjectToClass<T>(source));
            return result;
        }

        /// <summary>Đọc lần lượt <see cref="System.Data.Common.DbDataReader"/> đến hết và chuyển sang danh sách; không đóng reader của bên gọi.</summary>
        /// <param name="source">Reader cơ sở dữ liệu cụ thể.</param>
        /// <returns>Danh sách kết quả.</returns>
        // Thêm mới: DbDataReader đồng thời là IDataReader và IEnumerable nên cần overload riêng để lời gọi không bị mơ hồ.
        public static List<T> MapObjectsToList<T>(System.Data.Common.DbDataReader source) where T : new()
            => MapObjectsToList<T>((IDataReader)source);

        /// <summary>Chuyển mảng JSON dạng chuỗi hoặc JsonElement sang danh sách <typeparamref name="T"/>.</summary>
        /// <param name="source">Chuỗi chứa mảng JSON.</param>
        /// <returns>Danh sách kết quả.</returns>
        public static List<T> MapObjectsToList<T>(string source) where T : new()
        {
            if (source is null) throw new ArgumentNullException(nameof(source));
            using JsonDocument document = JsonDocument.Parse(source);
            return MapObjectsToList<T>(document.RootElement);
        }

        /// <summary>Chuyển mảng JSON sang danh sách <typeparamref name="T"/>.</summary>
        /// <param name="source">JsonElement chứa mảng.</param>
        /// <returns>Danh sách kết quả.</returns>
        public static List<T> MapObjectsToList<T>(JsonElement source) where T : new()
        {
            if (source.ValueKind != JsonValueKind.Array)
                throw new ArgumentException("Dữ liệu JSON phải là một mảng.", nameof(source));
            return MapObjectsToList<T>(source.EnumerateArray().Select(e => (object)e.Clone()));
        }

        /// <summary>Thử chuyển đối tượng mà không ném ngoại lệ ra ngoài.</summary>
        /// <param name="source">Dữ liệu nguồn.</param>
        /// <param name="result">Kết quả khi thành công; ngược lại là giá trị mặc định.</param>
        /// <param name="error">Thông báo lỗi tiếng Việt khi thất bại; ngược lại là null.</param>
        /// <returns>True nếu chuyển đổi thành công.</returns>
        public static bool TryMapObjectToClass<T>(object? source, [MaybeNullWhen(false)] out T result, out string? error) where T : new()
        {
            try
            {
                result = MapObjectToClass<T>(source);
                error = null;
                return true;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                result = default;
                error = ex.Message;
                return false;
            }
        }

        // Thêm mới: Cho phép nhận kết quả dưới dạng interface bằng cách chỉ định rõ class cài đặt interface đó.
        /// <summary>Chuyển đối tượng nguồn sang <typeparamref name="TClass"/> và trả về dưới dạng <typeparamref name="TInterface"/>.</summary>
        /// <typeparam name="TInterface">Interface (hoặc lớp cơ sở) muốn nhận về.</typeparam>
        /// <typeparam name="TClass">Class cụ thể cài đặt <typeparamref name="TInterface"/> và có constructor không tham số.</typeparam>
        /// <param name="source">Dữ liệu nguồn.</param>
        /// <returns>Đối tượng <typeparamref name="TClass"/> được trả về theo kiểu <typeparamref name="TInterface"/>.</returns>
        /// <example>
        /// <code>
        /// In_Login login = ObjectMapper.MapObjectToClass&lt;In_Login, En_Login&gt;(request);
        /// </code>
        /// </example>
        public static TInterface MapObjectToClass<TInterface, TClass>(object? source) where TClass : class, TInterface, new()
            => MapObjectToClass<TClass>(source);

        // Thêm mới: Trả về danh sách theo interface để bên gọi không phụ thuộc vào class cụ thể.
        /// <summary>Chuyển một tập dữ liệu sang danh sách <typeparamref name="TInterface"/>, mỗi phần tử là <typeparamref name="TClass"/>.</summary>
        /// <typeparam name="TInterface">Interface (hoặc lớp cơ sở) muốn nhận về.</typeparam>
        /// <typeparam name="TClass">Class cụ thể cài đặt <typeparamref name="TInterface"/> và có constructor không tham số.</typeparam>
        /// <param name="source">Tập dữ liệu; có thể là mảng JSON dưới dạng JsonElement.</param>
        /// <returns>Danh sách kết quả theo kiểu <typeparamref name="TInterface"/>.</returns>
        public static List<TInterface> MapObjectsToList<TInterface, TClass>(IEnumerable? source) where TClass : class, TInterface, new()
            => MapObjectsToList<TClass>(source).Cast<TInterface>().ToList();

        // Thêm mới: DataTable không phải IEnumerable nên cần overload riêng để chuyển trực tiếp các dòng dữ liệu.
        /// <summary>Chuyển toàn bộ dòng của <see cref="DataTable"/> sang danh sách <typeparamref name="TInterface"/>.</summary>
        /// <typeparam name="TInterface">Interface (hoặc lớp cơ sở) muốn nhận về.</typeparam>
        /// <typeparam name="TClass">Class cụ thể cài đặt <typeparamref name="TInterface"/> và có constructor không tham số.</typeparam>
        /// <param name="source">Bảng dữ liệu nguồn.</param>
        /// <returns>Danh sách kết quả theo kiểu <typeparamref name="TInterface"/>.</returns>
        public static List<TInterface> MapObjectsToList<TInterface, TClass>(DataTable source) where TClass : class, TInterface, new()
            => MapObjectsToList<TClass>(source).Cast<TInterface>().ToList();

        // Thêm mới: Thử ánh xạ sang interface mà không làm gián đoạn luồng xử lý khi dữ liệu không hợp lệ.
        /// <summary>Thử chuyển đối tượng sang <typeparamref name="TClass"/> và trả về <typeparamref name="TInterface"/> mà không ném ngoại lệ ra ngoài.</summary>
        /// <typeparam name="TInterface">Interface (hoặc lớp cơ sở) muốn nhận về.</typeparam>
        /// <typeparam name="TClass">Class cụ thể cài đặt <typeparamref name="TInterface"/> và có constructor không tham số.</typeparam>
        /// <param name="source">Dữ liệu nguồn.</param>
        /// <param name="result">Kết quả khi thành công; ngược lại là null.</param>
        /// <param name="error">Thông báo lỗi tiếng Việt khi thất bại; ngược lại là null.</param>
        /// <returns>True nếu chuyển đổi thành công.</returns>
        public static bool TryMapObjectToClass<TInterface, TClass>(object? source, [MaybeNullWhen(false)] out TInterface? result, out string? error) where TClass : class, TInterface, new()
        {
            if (TryMapObjectToClass<TClass>(source, out TClass? mapped, out error))
            {
                result = mapped;
                return true;
            }

            result = default;
            return false;
        }

        private static object? ConvertValue(object? value, Type targetType, MappingContext context, string path, int depth)
        {
            if (depth > MaxDepth)
                throw new InvalidOperationException($"Dữ liệu tại '{path}' vượt quá độ sâu ánh xạ cho phép ({MaxDepth}).");

            if (value is JsonDocument jsonDocument) value = jsonDocument.RootElement;

            if (value is JsonElement element)
            {
                if (targetType == typeof(JsonElement) || targetType == typeof(JsonElement?)) return element.Clone();

                switch (element.ValueKind)
                {
                    case JsonValueKind.Null:
                    case JsonValueKind.Undefined:
                        return GetDefault(targetType);
                    case JsonValueKind.String:
                        value = element.GetString();
                        break;
                    case JsonValueKind.Number:
                        if (element.TryGetInt64(out long longValue)) value = longValue;
                        else if (element.TryGetDecimal(out decimal decimalValue)) value = decimalValue;
                        else value = element.GetDouble();
                        break;
                    case JsonValueKind.True:
                        value = true;
                        break;
                    case JsonValueKind.False:
                        value = false;
                        break;
                    default:
                        value = element.Clone();
                        break;
                }
            }

            if (IsNull(value)) return GetDefault(targetType);
            object source = value!;

            Type underlying = Nullable.GetUnderlyingType(targetType) ?? targetType;

            // Thêm mới: Chuyển JSON thành kiểu CLR thông thường khi đích là object để không để lộ cấu trúc JSON.
            if (underlying == typeof(object) && source is JsonElement objectJson)
                return ConvertJsonToObject(objectJson, context, path, depth);

            if (underlying.IsInstanceOfType(source)) return source;

            if (IsSimple(underlying))
                return ConvertSimple(source, underlying);

            if (underlying == typeof(byte[]))
            {
                if (source is string base64) return Convert.FromBase64String(base64);
                throw Unsupported(source, underlying);
            }

            bool track = !source.GetType().IsValueType;
            if (track && context.TryGet(source, underlying, out object? existing)) return existing;

            if (TryGetDictionaryTypes(underlying, out Type? keyType, out Type? itemValueType))
            {
                Type dictionaryType = typeof(Dictionary<,>).MakeGenericType(keyType!, itemValueType!);
                IDictionary dictionary = keyType == typeof(string)
                    ? (IDictionary)Activator.CreateInstance(dictionaryType, StringComparer.OrdinalIgnoreCase)!
                    : (IDictionary)Activator.CreateInstance(dictionaryType)!;
                if (!underlying.IsAssignableFrom(dictionaryType)) throw Unsupported(source, underlying);
                if (track) context.Set(source, underlying, dictionary);

                foreach (KeyValuePair<object, object?> pair in GetDictionaryEntries(source))
                {
                    object? key = ConvertValue(pair.Key, keyType!, context, path, depth + 1);
                    if (key is null) throw new InvalidCastException($"Khóa của dictionary tại '{path}' không được null.");
                    dictionary[key] = ConvertValue(pair.Value, itemValueType!, context, $"{path}[{key}]", depth + 1);
                }
                return dictionary;
            }

            if (TryGetCollectionElementType(underlying, out Type? elementType))
            {
                if (!TryGetItems(source, out List<object?>? items)) throw Unsupported(source, underlying);

                if (underlying.IsArray)
                {
                    Array array = Array.CreateInstance(elementType!, items!.Count);
                    if (track) context.Set(source, underlying, array);
                    for (int i = 0; i < items.Count; i++)
                        array.SetValue(ConvertValue(items[i], elementType!, context, $"{path}[{i}]", depth + 1), i);
                    return array;
                }

                object collection = underlying.IsInterface
                    ? Activator.CreateInstance(typeof(List<>).MakeGenericType(elementType!))!
                    : Activator.CreateInstance(underlying)!;
                Type collectionInterface = typeof(ICollection<>).MakeGenericType(elementType!);
                MethodInfo add = collectionInterface.GetMethod("Add")!;
                if (track) context.Set(source, underlying, collection);
                for (int i = 0; i < items!.Count; i++)
                {
                    object? converted = ConvertValue(items[i], elementType!, context, $"{path}[{i}]", depth + 1);
                    add.Invoke(collection, new[] { converted });
                }
                return collection;
            }

            // Sửa: Báo lỗi rõ và gợi ý overload chỉ định class cài đặt khi đích là interface hoặc lớp trừu tượng.
            // Đặt sau các nhánh xử lý tập hợp và trả về nguồn cùng kiểu để giữ nguyên các chuyển đổi đang hoạt động.
            // Ném InvalidCastException để lớp ngoài bổ sung tên thuộc tính lồng nhau rồi bọc thành ObjectMappingException như trước.
            if (underlying.IsAbstract || underlying.IsInterface)
            {
                string kind = underlying.IsInterface ? "interface" : "lớp trừu tượng";
                throw new InvalidCastException(
                    $"Không thể khởi tạo trực tiếp {kind} '{underlying.Name}'. " +
                    "Hãy dùng MapObjectToClass<TInterface, TClass>(source), trong đó TClass là class cụ thể cài đặt hoặc kế thừa TInterface.");
            }
            if (underlying == typeof(object))
                throw Unsupported(source, underlying);

            Dictionary<string, object?> fields = ReadFields(source);
            object target = Activator.CreateInstance(underlying)
                ?? throw new InvalidOperationException($"Không thể khởi tạo kiểu '{underlying.Name}'.");
            // Thêm mới: Lưu đối tượng trước khi gán thuộc tính để xử lý tham chiếu vòng mà không lặp vô hạn.
            if (track) context.Set(source, underlying, target);

            foreach (TargetProperty property in GetMetadata(underlying).Writable)
            {
                object? fieldValue = null;
                bool found = false;
                if (property.SourceName is not null)
                    found = fields.TryGetValue(property.SourceName, out fieldValue);
                if (!found)
                    found = fields.TryGetValue(property.Property.Name, out fieldValue);
                if (!found) continue; // Giữ giá trị khởi tạo mặc định của đích nếu nguồn không có trường này.

                string propertyPath = $"{path}.{property.Property.Name}";
                try
                {
                    object? converted = ConvertValue(fieldValue, property.Property.PropertyType, context, propertyPath, depth + 1);
                    property.Property.SetValue(target, converted);
                }
                catch (ObjectMappingException)
                {
                    throw;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    string sourceTypeName = IsNull(fieldValue) ? "null" : fieldValue!.GetType().Name;
                    throw new ObjectMappingException(
                        $"Không thể chuyển thuộc tính '{propertyPath}' từ kiểu '{sourceTypeName}' sang '{property.Property.PropertyType.Name}': {GetInnerMessage(ex)}", ex);
                }
            }

            return target;
        }

        private static Dictionary<string, object?> ReadFields(object source)
        {
            var fields = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

            if (source is DataRowView rowView) source = rowView.Row;

            if (source is DataRow row)
            {
                foreach (DataColumn column in row.Table.Columns)
                    fields[column.ColumnName] = row[column];
                return fields;
            }

            if (source is IDataRecord record)
            {
                // Thêm mới: Chỉ đọc dòng hiện tại, không tự dịch chuyển reader.
                for (int i = 0; i < record.FieldCount; i++)
                {
                    string name = record.GetName(i);
                    fields[name] = record.IsDBNull(i) ? null : record.GetValue(i);
                }
                return fields;
            }

            if (source is JsonElement json)
            {
                if (json.ValueKind != JsonValueKind.Object) throw new InvalidCastException("Dữ liệu JSON nguồn phải là một đối tượng.");
                foreach (JsonProperty property in json.EnumerateObject())
                    fields[property.Name] = property.Value.Clone();
                return fields;
            }

            if (IsDictionary(source))
            {
                foreach (KeyValuePair<object, object?> pair in GetDictionaryEntries(source))
                {
                    string? key = Convert.ToString(pair.Key, CultureInfo.InvariantCulture);
                    if (key is not null) fields[key] = pair.Value;
                }
                return fields;
            }

            if (IsSimple(source.GetType()) || source is IEnumerable)
                throw new InvalidCastException($"Kiểu nguồn '{source.GetType().Name}' không phải đối tượng có thể ánh xạ theo thuộc tính.");

            foreach (PropertyInfo property in GetMetadata(source.GetType()).Readable)
                fields[property.Name] = property.GetValue(source);

            return fields;
        }

        private static bool IsDictionary(object source)
        {
            // Thêm mới: ExpandoObject, Dictionary và ReadOnlyDictionary đều được đọc theo khóa/giá trị.
            if (source is IReadOnlyDictionary<string, object?> || source is IDictionary) return true;
            return FindDictionaryInterface(source.GetType()) is not null;
        }

        private static Type? FindDictionaryInterface(Type type)
        {
            if (type.IsGenericType)
            {
                Type definition = type.GetGenericTypeDefinition();
                if (definition == typeof(IDictionary<,>) || definition == typeof(IReadOnlyDictionary<,>)) return type;
            }
            foreach (Type item in type.GetInterfaces())
            {
                if (!item.IsGenericType) continue;
                Type definition = item.GetGenericTypeDefinition();
                if (definition == typeof(IDictionary<,>) || definition == typeof(IReadOnlyDictionary<,>)) return item;
            }
            return null;
        }

        private static IEnumerable<KeyValuePair<object, object?>> GetDictionaryEntries(object source)
        {
            var entries = new List<KeyValuePair<object, object?>>();
            if (source is JsonElement json)
            {
                if (json.ValueKind != JsonValueKind.Object) throw new InvalidCastException("Dữ liệu JSON phải là đối tượng để chuyển sang dictionary.");
                foreach (JsonProperty property in json.EnumerateObject())
                    entries.Add(new(property.Name, property.Value.Clone()));
                return entries;
            }

            Type? dictionaryInterface = FindDictionaryInterface(source.GetType());
            if (dictionaryInterface is not null)
            {
                Type pairType = typeof(KeyValuePair<,>).MakeGenericType(dictionaryInterface.GetGenericArguments());
                PropertyInfo keyProperty = pairType.GetProperty("Key")!;
                PropertyInfo valueProperty = pairType.GetProperty("Value")!;
                foreach (object pair in (IEnumerable)source)
                    entries.Add(new(keyProperty.GetValue(pair)!, valueProperty.GetValue(pair)));
                return entries;
            }

            if (source is IDictionary dictionary)
            {
                foreach (DictionaryEntry entry in dictionary)
                    entries.Add(new(entry.Key, entry.Value));
                return entries;
            }

            foreach (KeyValuePair<string, object?> field in ReadFields(source))
                entries.Add(new(field.Key, field.Value));
            return entries;
        }

        private static bool TryGetDictionaryTypes(Type type, out Type? keyType, out Type? valueType)
        {
            keyType = null;
            valueType = null;
            if (!type.IsGenericType) return false;
            Type definition = type.GetGenericTypeDefinition();
            if (definition != typeof(Dictionary<,>) && definition != typeof(IDictionary<,>) && definition != typeof(IReadOnlyDictionary<,>))
                return false;
            Type[] args = type.GetGenericArguments();
            keyType = args[0];
            valueType = args[1];
            return true;
        }

        private static bool TryGetCollectionElementType(Type type, out Type? elementType)
        {
            elementType = null;
            if (type.IsArray && type.GetArrayRank() == 1)
            {
                elementType = type.GetElementType();
                return true;
            }
            if (!type.IsGenericType) return false;
            Type definition = type.GetGenericTypeDefinition();
            if (definition == typeof(List<>) || definition == typeof(HashSet<>) ||
                definition == typeof(IEnumerable<>) || definition == typeof(ICollection<>) ||
                definition == typeof(IList<>) || definition == typeof(IReadOnlyCollection<>) ||
                definition == typeof(IReadOnlyList<>))
            {
                elementType = type.GetGenericArguments()[0];
                return true;
            }
            return false;
        }

        private static bool TryGetItems(object source, out List<object?>? items)
        {
            items = null;
            if (source is JsonElement json)
            {
                if (json.ValueKind != JsonValueKind.Array) return false;
                items = json.EnumerateArray().Select(e => (object?)e.Clone()).ToList();
                return true;
            }
            if (source is DataTable table)
            {
                items = table.Rows.Cast<object?>().ToList();
                return true;
            }
            if (source is string || source is IDataRecord || source is not IEnumerable enumerable)
                return false;

            items = new List<object?>();
            foreach (object? item in enumerable) items.Add(item);
            return true;
        }

        private static object? ConvertJsonToObject(JsonElement json, MappingContext context, string path, int depth)
        {
            if (json.ValueKind == JsonValueKind.Object)
                return ConvertValue(json, typeof(Dictionary<string, object?>), context, path, depth + 1);
            return ConvertValue(json, typeof(List<object?>), context, path, depth + 1);
        }

        private static bool IsSimple(Type type)
        {
            Type t = Nullable.GetUnderlyingType(type) ?? type;
            return t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal) ||
                   t == typeof(Guid) || t == typeof(DateTime) || t == typeof(DateTimeOffset) ||
                   t == typeof(DateOnly) || t == typeof(TimeOnly) || t == typeof(TimeSpan) || t == typeof(Uri);
        }

        private static object ConvertSimple(object source, Type targetType)
        {
            CultureInfo culture = CultureInfo.InvariantCulture;

            if (targetType == typeof(string))
            {
                return source switch
                {
                    DateTime dateTime => dateTime.ToString("O", culture),
                    DateTimeOffset dateTimeOffset => dateTimeOffset.ToString("O", culture),
                    DateOnly dateOnly => dateOnly.ToString("O", culture),
                    TimeOnly timeOnly => timeOnly.ToString("O", culture),
                    byte[] bytes => Convert.ToBase64String(bytes),
                    IFormattable formattable => formattable.ToString(null, culture),
                    _ when IsSimple(source.GetType()) => source.ToString() ?? string.Empty,
                    _ => throw Unsupported(source, targetType)
                };
            }

            string? text = source as string;
            if (text is not null) text = text.Trim();

            if (targetType.IsEnum)
            {
                if (text is not null)
                {
                    if (Enum.TryParse(targetType, text, true, out object? parsed) && parsed is not null)
                    {
                        return parsed;
                    }
                    throw Unsupported(source, targetType);
                }
                if (IsNumeric(source) || source.GetType().IsEnum)
                {
                    Type enumBase = Enum.GetUnderlyingType(targetType);
                    object numeric = source.GetType().IsEnum ? Convert.ChangeType(source, Enum.GetUnderlyingType(source.GetType()), culture) : source;
                    return Enum.ToObject(targetType, Convert.ChangeType(numeric, enumBase, culture));
                }
                throw Unsupported(source, targetType);
            }

            if (source.GetType().IsEnum)
            {
                if (IsNumeric(targetType))
                    return Convert.ChangeType(Convert.ChangeType(source, Enum.GetUnderlyingType(source.GetType()), culture), targetType, culture);
                if (targetType == typeof(bool))
                    return Convert.ToInt64(source, culture) != 0;
            }

            if (targetType == typeof(Guid))
            {
                if (text is not null && Guid.TryParse(text, out Guid guid)) return guid;
                if (source is byte[] bytes && bytes.Length == 16) return new Guid(bytes);
                throw Unsupported(source, targetType);
            }

            if (targetType == typeof(bool))
            {
                if (text is not null)
                {
                    if (bool.TryParse(text, out bool boolean)) return boolean;
                    if (text == "1" || text.Equals("yes", StringComparison.OrdinalIgnoreCase)) return true;
                    if (text == "0" || text.Equals("no", StringComparison.OrdinalIgnoreCase)) return false;
                    throw Unsupported(source, targetType);
                }
                if (IsNumeric(source)) return Convert.ToDecimal(source, culture) != 0m;
                throw Unsupported(source, targetType);
            }

            if (targetType == typeof(DateTime))
            {
                if (source is DateTimeOffset offset) return offset.DateTime;
                if (source is DateOnly date) return date.ToDateTime(TimeOnly.MinValue);
                if (text is not null && DateTime.TryParse(text, culture, DateTimeStyles.RoundtripKind, out DateTime parsed)) return parsed;
                throw Unsupported(source, targetType);
            }

            if (targetType == typeof(DateTimeOffset))
            {
                if (source is DateTime dateTime) return new DateTimeOffset(dateTime);
                if (source is DateOnly date) return new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue));
                if (text is not null && DateTimeOffset.TryParse(text, culture, DateTimeStyles.RoundtripKind, out DateTimeOffset parsed)) return parsed;
                throw Unsupported(source, targetType);
            }

            if (targetType == typeof(DateOnly))
            {
                if (source is DateTime dateTime) return DateOnly.FromDateTime(dateTime);
                if (source is DateTimeOffset offset) return DateOnly.FromDateTime(offset.DateTime);
                if (text is not null)
                {
                    if (DateOnly.TryParse(text, culture, DateTimeStyles.None, out DateOnly parsed)) return parsed;
                    if (DateTime.TryParse(text, culture, DateTimeStyles.RoundtripKind, out DateTime full)) return DateOnly.FromDateTime(full);
                }
                throw Unsupported(source, targetType);
            }

            if (targetType == typeof(TimeOnly))
            {
                if (source is TimeSpan span && span >= TimeSpan.Zero && span < TimeSpan.FromDays(1)) return TimeOnly.FromTimeSpan(span);
                if (source is DateTime dateTime) return TimeOnly.FromDateTime(dateTime);
                if (source is DateTimeOffset offset) return TimeOnly.FromDateTime(offset.DateTime);
                if (text is not null && TimeOnly.TryParse(text, culture, DateTimeStyles.None, out TimeOnly parsed)) return parsed;
                throw Unsupported(source, targetType);
            }

            if (targetType == typeof(TimeSpan))
            {
                if (source is TimeOnly time) return time.ToTimeSpan();
                if (text is not null && TimeSpan.TryParse(text, culture, out TimeSpan parsed)) return parsed;
                throw Unsupported(source, targetType);
            }

            if (targetType == typeof(Uri))
            {
                if (text is not null && Uri.TryCreate(text, UriKind.RelativeOrAbsolute, out Uri? uri)) return uri;
                throw Unsupported(source, targetType);
            }

            if (targetType == typeof(char))
            {
                if (text is not null && text.Length == 1) return text[0];
                if (IsNumeric(source)) return Convert.ToChar(source, culture);
                throw Unsupported(source, targetType);
            }

            if (IsNumeric(targetType) && (IsNumeric(source) || source is bool || source is char || text is not null))
            {
                if (text is not null && text.Length == 0) throw Unsupported(source, targetType);
                return Convert.ChangeType(text ?? source, targetType, culture);
            }

            throw Unsupported(source, targetType);
        }

        private static bool IsNumeric(object source) => IsNumeric(source.GetType());

        private static bool IsNumeric(Type type)
        {
            switch (Type.GetTypeCode(type))
            {
                case TypeCode.SByte:
                case TypeCode.Byte:
                case TypeCode.Int16:
                case TypeCode.UInt16:
                case TypeCode.Int32:
                case TypeCode.UInt32:
                case TypeCode.Int64:
                case TypeCode.UInt64:
                case TypeCode.Single:
                case TypeCode.Double:
                case TypeCode.Decimal:
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsNull(object? value)
            => value is null || value is DBNull ||
               (value is JsonElement json && (json.ValueKind == JsonValueKind.Null || json.ValueKind == JsonValueKind.Undefined));

        private static object? GetDefault(Type type)
            => type.IsValueType && Nullable.GetUnderlyingType(type) is null ? Activator.CreateInstance(type) : null;

        private static InvalidCastException Unsupported(object source, Type targetType)
            => new($"Không hỗ trợ chuyển đổi từ '{source.GetType().Name}' sang '{targetType.Name}'.");

        private static string GetInnerMessage(Exception ex)
        {
            while (ex is TargetInvocationException { InnerException: not null } invocation)
                ex = invocation.InnerException!;

            // Thêm mới: Không đưa giá trị gốc vào thông báo lỗi để tránh lộ mật khẩu hoặc dữ liệu cá nhân.
            if (ex is FormatException) return "Giá trị không đúng định dạng.";
            if (ex is OverflowException) return "Giá trị vượt quá phạm vi của kiểu đích.";
            if (ex is JsonException) return "Chuỗi JSON không hợp lệ.";
            return ex.Message;
        }

        private static TypeMetadata GetMetadata(Type type)
            => _metadataCache.GetOrAdd(type, static t => new TypeMetadata(t));

        private sealed class TargetProperty
        {
            public TargetProperty(PropertyInfo property, string? sourceName)
            {
                Property = property;
                SourceName = sourceName;
            }

            public PropertyInfo Property { get; }
            public string? SourceName { get; }
        }

        private sealed class TypeMetadata
        {
            public TypeMetadata(Type type)
            {
                var unique = new Dictionary<string, PropertyInfo>(StringComparer.Ordinal);
                // Thêm mới: Ưu tiên thuộc tính của lớp con khi lớp con che thuộc tính lớp cha.
                for (Type? current = type; current is not null; current = current.BaseType)
                {
                    foreach (PropertyInfo property in current.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                    {
                        if (property.GetIndexParameters().Length != 0) continue;
                        if (!unique.ContainsKey(property.Name)) unique.Add(property.Name, property);
                    }
                }

                var writable = new List<TargetProperty>();
                var readable = new List<PropertyInfo>();
                foreach (PropertyInfo property in unique.Values)
                {
                    if (property.GetCustomAttribute<MapIgnoreAttribute>(true) is not null) continue;

                    if (property.GetGetMethod() is not null) readable.Add(property);
                    if (property.GetSetMethod() is not null)
                        writable.Add(new TargetProperty(property, property.GetCustomAttribute<MapFromAttribute>(true)?.SourceName));
                }
                Writable = writable.ToArray();
                Readable = readable.ToArray();
            }

            public TargetProperty[] Writable { get; }
            public PropertyInfo[] Readable { get; }
        }

        private sealed class MappingContext
        {
            private readonly Dictionary<object, Dictionary<Type, object>> _seen = new(ReferenceEqualityComparer.Instance);

            public bool TryGet(object source, Type targetType, out object? result)
            {
                result = null;
                return _seen.TryGetValue(source, out Dictionary<Type, object>? targets) && targets.TryGetValue(targetType, out result);
            }

            public void Set(object source, Type targetType, object result)
            {
                if (!_seen.TryGetValue(source, out Dictionary<Type, object>? targets))
                {
                    targets = new Dictionary<Type, object>();
                    _seen.Add(source, targets);
                }
                targets[targetType] = result;
            }
        }
    }
}
