// Thêm mới: Bộ nhớ đệm (ConcurrentDictionary) phản chiếu metadata lớp/interface thực thể giúp sinh truy vấn nhanh, không lặp reflection.
using Contellation.General.Interfaces.Server;
using System.Collections.Concurrent;
using System.Reflection;

namespace Contellation.Genaral.Servers.SQLServer
{
    /// <summary>
    /// Cache metadata của lớp/interface thực thể SQL theo từng <see cref="Type"/>.
    /// Hỗ trợ thu thập thuộc tính từ cả lớp kế thừa và cây interface kế thừa.
    /// </summary>
    public static class SqlEntityMetadataCache
    {
        private static readonly ConcurrentDictionary<Type, SqlEntityMetadata> _cache = new();

        /// <summary>Lấy hoặc tạo metadata đã cache cho <paramref name="entityType"/>.</summary>
        public static SqlEntityMetadata GetOrAdd(Type entityType)
        {
            if (entityType is null) throw new ArgumentNullException(nameof(entityType));
            return _cache.GetOrAdd(entityType, BuildMetadata);
        }

        private static SqlEntityMetadata BuildMetadata(Type type)
        {
            SqlTableAttribute? tableAttr = FindAttribute<SqlTableAttribute>(type);
            SqlViewAttribute? viewAttr = FindAttribute<SqlViewAttribute>(type);

            string schema = tableAttr?.Schema ?? viewAttr?.Schema ?? "dbo";
            string tableName = tableAttr?.Name ?? viewAttr?.Name ?? StripPrefix(type.Name);
            string? viewName = viewAttr?.Name ?? tableAttr?.ViewName;
            string? viewSchema = viewAttr?.Schema ?? tableAttr?.Schema;

            List<PropertyInfo> properties = CollectProperties(type);
            var columns = new List<SqlColumnMetadata>(properties.Count);

            foreach (PropertyInfo prop in properties)
            {
                if (prop.GetIndexParameters().Length > 0) continue;
                if (prop.GetCustomAttribute<SqlIgnoreAttribute>(true) is not null) continue;
                if (!IsSupportedScalarType(prop.PropertyType)) continue;

                SqlColumnAttribute? colAttr = prop.GetCustomAttribute<SqlColumnAttribute>(true);
                string colName = colAttr?.Name ?? prop.Name;
                bool isKey = prop.GetCustomAttribute<SqlKeyAttribute>(true) is not null;
                bool isIdentity = prop.GetCustomAttribute<SqlIdentityAttribute>(true) is not null;
                bool isReadOnly = colAttr?.ReadOnly == true || (!prop.CanWrite && !type.IsInterface);
                bool isTenant = prop.GetCustomAttribute<SqlTenantColumnAttribute>(true) is not null;
                bool isSoftDelete = prop.GetCustomAttribute<SqlSoftDeleteColumnAttribute>(true) is not null;

                columns.Add(new SqlColumnMetadata(prop, colName, isKey, isIdentity, isReadOnly, isTenant, isSoftDelete)
                {
                    // Thêm mới: Chuyển cấu hình ánh xạ bảng/View từ thuộc tính sang metadata.
                    TableColumnName = colAttr?.TableName is null ? null : SqlEntityMetadata.EscapePart(colAttr.TableName),
                    IsViewOnly = colAttr?.ViewOnly == true
                });
            }

            if (columns.Count == 0)
                throw new InvalidOperationException($"Kiểu '{type.Name}' không có cột SQL hợp lệ nào để sinh truy vấn.");

            return new SqlEntityMetadata(type, schema, tableName, viewSchema, viewName, columns);
        }

        private static TAttr? FindAttribute<TAttr>(Type type) where TAttr : Attribute
        {
            TAttr? direct = type.GetCustomAttribute<TAttr>(true);
            if (direct is not null) return direct;

            foreach (Type iface in type.GetInterfaces())
            {
                TAttr? fromIface = iface.GetCustomAttribute<TAttr>(true);
                if (fromIface is not null) return fromIface;
            }
            return null;
        }

        private static List<PropertyInfo> CollectProperties(Type type)
        {
            // Gom thuộc tính từ cả cây kế thừa (kể cả interface kế thừa nhiều interface), loại trùng theo tên.
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var list = new List<PropertyInfo>();

            if (type.IsInterface)
            {
                var queue = new Queue<Type>();
                var visited = new HashSet<Type>();
                queue.Enqueue(type);
                while (queue.Count > 0)
                {
                    Type current = queue.Dequeue();
                    if (!visited.Add(current)) continue;
                    foreach (PropertyInfo p in current.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                    {
                        if (seen.Add(p.Name)) list.Add(p);
                    }
                    foreach (Type parent in current.GetInterfaces())
                        queue.Enqueue(parent);
                }
            }
            else
            {
                foreach (PropertyInfo p in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (seen.Add(p.Name)) list.Add(p);
                }
            }

            return list;
        }

        private static bool IsSupportedScalarType(Type type)
        {
            Type underlying = Nullable.GetUnderlyingType(type) ?? type;
            return underlying.IsPrimitive
                   || underlying.IsEnum
                   || underlying == typeof(string)
                   || underlying == typeof(decimal)
                   || underlying == typeof(DateTime)
                   || underlying == typeof(DateTimeOffset)
                   || underlying == typeof(TimeSpan)
                   || underlying == typeof(Guid)
                   || underlying == typeof(byte[]);
        }

        private static string StripPrefix(string typeName)
        {
            // Tự động bỏ tiền tố quy ước En_ hoặc In_ khi lớp/interface không gắn [SqlTable].
            if (typeName.StartsWith("En_", StringComparison.Ordinal) || typeName.StartsWith("In_", StringComparison.Ordinal))
                return typeName.Substring(3);
            return typeName;
        }
    }
}
