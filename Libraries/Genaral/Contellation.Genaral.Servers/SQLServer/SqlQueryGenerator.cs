// Thêm mới: Bộ sinh câu lệnh T-SQL tham số hóa tự động từ lớp/interface, tự gắn lọc đa công ty (CompanyId) và xóa mềm (IsDeleted).
using Contellation.General.Interfaces.Server;
// Thêm mới: Dùng tham số có kiểu để giữ thông tin kiểu dữ liệu của cột khi giá trị null.
using Contellation.Genaral.Servers.Tds;
using System.Reflection;
using System.Text;

// Sửa: Bộ sinh truy vấn phân biệt cột của bảng gốc và View, đồng thời trả kết quả theo tên thuộc tính DTO.

namespace Contellation.Genaral.Servers.SQLServer
{
    /// <summary>
    /// Cài đặt chuẩn của <see cref="In_SqlQueryGenerator"/>.
    /// Toàn bộ tên bảng/cột lấy từ metadata whitelist đã cache; toàn bộ giá trị truyền qua tham số <c>@p</c> để chống SQL Injection.
    /// </summary>
    public sealed class SqlQueryGenerator : In_SqlQueryGenerator
    {
        /// <summary>Thể hiện dùng chung không trạng thái (thread-safe).</summary>
        public static SqlQueryGenerator Default { get; } = new();

        /// <inheritdoc />
        public SqlGeneratedCommand BuildSelect(Type entityType, SqlQueryFilter? filter = null)
        {
            SqlEntityMetadata meta = SqlEntityMetadataCache.GetOrAdd(entityType);
            string source = (filter?.UseView == true && meta.EscapedView is not null) ? meta.EscapedView : meta.EscapedTable;
            // Sửa: Chọn cột phù hợp với bảng hoặc View và đặt bí danh theo thuộc tính DTO.
            string columns = string.Join(", ", meta.AllColumns.Select(c => SelectColumn(c, filter?.UseView == true && meta.EscapedView is not null)));

            var parameters = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            string whereClause = BuildWhereClause(meta, filter, parameters);

            var sb = new StringBuilder();
            sb.Append("SELECT ").Append(columns).Append(" FROM ").Append(source);
            if (!string.IsNullOrEmpty(whereClause))
                sb.Append(" WHERE ").Append(whereClause);

            SqlColumnMetadata? orderCol = !string.IsNullOrWhiteSpace(filter?.OrderBy)
                ? meta.ResolveColumn(filter.OrderBy)
                : (meta.KeyColumn ?? meta.AllColumns[0]);

            string direction = filter?.OrderDescending == true ? "DESC" : "ASC";
            sb.Append(" ORDER BY ").Append(SourceColumn(orderCol, filter?.UseView == true && meta.EscapedView is not null)).Append(' ').Append(direction);

            if (filter is not null && filter.PageIndex > 0 && filter.PageSize > 0)
            {
                int safeSize = Math.Clamp(filter.PageSize, 1, 500);
                int offset = (filter.PageIndex - 1) * safeSize;
                parameters["@__offset"] = offset;
                parameters["@__pageSize"] = safeSize;
                sb.Append(" OFFSET @__offset ROWS FETCH NEXT @__pageSize ROWS ONLY");
            }

            return new SqlGeneratedCommand(sb.ToString(), parameters);
        }

        /// <inheritdoc />
        public SqlGeneratedCommand BuildSelectById(Type entityType, object id, IReadOnlyCollection<string>? allowedCompanyIds = null, bool useView = false)
        {
            if (id is null) throw new ArgumentNullException(nameof(id));
            SqlEntityMetadata meta = SqlEntityMetadataCache.GetOrAdd(entityType);
            SqlColumnMetadata key = RequireKey(meta);

            string source = (useView && meta.EscapedView is not null) ? meta.EscapedView : meta.EscapedTable;
            // Sửa: Chọn cột phù hợp với bảng hoặc View và đặt bí danh theo thuộc tính DTO.
            string columns = string.Join(", ", meta.AllColumns.Select(c => SelectColumn(c, useView && meta.EscapedView is not null)));
            var parameters = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["@__id"] = id };
            var conditions = new List<string> { $"{SourceColumn(key, useView && meta.EscapedView is not null)} = @__id" };

            if (meta.SoftDeleteColumn is not null)
                conditions.Add($"{SourceColumn(meta.SoftDeleteColumn, useView && meta.EscapedView is not null)} = 0");

            // Thay đổi lời gọi: giữ đúng cột công ty khi đọc theo khóa.
            AppendTenantCondition(meta, allowedCompanyIds, conditions, parameters, useView && meta.EscapedView is not null);

            string sql = $"SELECT TOP (1) {columns} FROM {source} WHERE {string.Join(" AND ", conditions)}";
            return new SqlGeneratedCommand(sql, parameters);
        }

        /// <inheritdoc />
        public SqlGeneratedCommand BuildCount(Type entityType, SqlQueryFilter? filter = null)
        {
            SqlEntityMetadata meta = SqlEntityMetadataCache.GetOrAdd(entityType);
            string source = (filter?.UseView == true && meta.EscapedView is not null) ? meta.EscapedView : meta.EscapedTable;
            var parameters = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            string whereClause = BuildWhereClause(meta, filter, parameters);

            string sql = string.IsNullOrEmpty(whereClause)
                ? $"SELECT COUNT(1) FROM {source}"
                : $"SELECT COUNT(1) FROM {source} WHERE {whereClause}";
            return new SqlGeneratedCommand(sql, parameters);
        }

        /// <inheritdoc />
        public SqlGeneratedCommand BuildInsert(Type entityType, object entity, bool returnIdentity = false)
        {
            if (entity is null) throw new ArgumentNullException(nameof(entity));
            SqlEntityMetadata meta = SqlEntityMetadataCache.GetOrAdd(entityType);
            if (meta.InsertableColumns.Count == 0)
                throw new InvalidOperationException($"Thực thể '{entityType.Name}' không có cột nào cho phép INSERT.");

            // Thêm mới: Trong request API, luôn ép CompanyId của bản ghi mới theo công ty đang làm việc (cmp), không tin giá trị client hay giá trị mặc định 'CMP_A' của CSDL.
            SqlTenantScope? scope = SqlTenantScopeAccessor.Current;
            if (scope is not null && meta.TenantColumn is not null && !meta.TenantColumn.IsViewOnly
                && meta.TenantColumn.Property.CanWrite && !string.IsNullOrWhiteSpace(scope.ActiveCompanyId))
            {
                meta.TenantColumn.Property.SetValue(entity, scope.ActiveCompanyId);
            }

            var colNames = new List<string>(meta.InsertableColumns.Count);
            var paramNames = new List<string>(meta.InsertableColumns.Count);
            var parameters = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < meta.InsertableColumns.Count; i++)
            {
                SqlColumnMetadata col = meta.InsertableColumns[i];
                string pName = $"@p{i}";
                colNames.Add(BaseColumn(col));
                paramNames.Add(pName);
                // Sửa: Gửi NULL đúng kiểu của cột, đặc biệt với dữ liệu nhị phân.
                parameters[pName] = TypedValue(pName, col.Property.GetValue(entity), col.Property.PropertyType);
            }

            string sql = $"INSERT INTO {meta.EscapedTable} ({string.Join(", ", colNames)}) VALUES ({string.Join(", ", paramNames)})";
            if (returnIdentity)
                sql += "; SELECT SCOPE_IDENTITY();";

            return new SqlGeneratedCommand(sql, parameters);
        }

        /// <inheritdoc />
        public SqlGeneratedCommand BuildUpdate(Type entityType, object entity, IReadOnlyCollection<string>? allowedCompanyIds = null)
        {
            if (entity is null) throw new ArgumentNullException(nameof(entity));
            SqlEntityMetadata meta = SqlEntityMetadataCache.GetOrAdd(entityType);
            SqlColumnMetadata key = RequireKey(meta);
            if (meta.UpdatableColumns.Count == 0)
                throw new InvalidOperationException($"Thực thể '{entityType.Name}' không có cột nào cho phép UPDATE.");

            var setClauses = new List<string>(meta.UpdatableColumns.Count);
            var parameters = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < meta.UpdatableColumns.Count; i++)
            {
                SqlColumnMetadata col = meta.UpdatableColumns[i];
                // Không cho phép tự đổi CompanyId khi cập nhật để bảo vệ cô lập dữ liệu đa công ty.
                if (col.IsTenantColumn || (meta.TenantColumn is not null && ReferenceEquals(col, meta.TenantColumn)))
                    continue;

                string pName = $"@p{i}";
                setClauses.Add($"{BaseColumn(col)} = {pName}");
                // Sửa: Gửi NULL đúng kiểu của cột, đặc biệt với dữ liệu nhị phân.
                parameters[pName] = TypedValue(pName, col.Property.GetValue(entity), col.Property.PropertyType);
            }

            parameters["@__id"] = key.Property.GetValue(entity)
                ?? throw new InvalidOperationException($"Giá trị khóa chính '{key.PropertyName}' không được null khi UPDATE.");

            var conditions = new List<string> { $"{BaseColumn(key)} = @__id" };
            AppendTenantCondition(meta, allowedCompanyIds, conditions, parameters);

            string sql = $"UPDATE {meta.EscapedTable} SET {string.Join(", ", setClauses)} WHERE {string.Join(" AND ", conditions)}";
            return new SqlGeneratedCommand(sql, parameters);
        }

        /// <inheritdoc />
        public SqlGeneratedCommand BuildSoftDelete(Type entityType, object id, string? updatedBy = null, IReadOnlyCollection<string>? allowedCompanyIds = null)
        {
            if (id is null) throw new ArgumentNullException(nameof(id));
            SqlEntityMetadata meta = SqlEntityMetadataCache.GetOrAdd(entityType);
            SqlColumnMetadata key = RequireKey(meta);
            if (meta.SoftDeleteColumn is null)
                throw new InvalidOperationException($"Thực thể '{entityType.Name}' không có cột xóa mềm (IsDeleted).");

            var parameters = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["@__id"] = id };
            var sets = new List<string> { $"{BaseColumn(meta.SoftDeleteColumn)} = 1" };

            if (meta.UpdateTimeColumn is not null)
                sets.Add($"{BaseColumn(meta.UpdateTimeColumn)} = GETDATE()");

            if (meta.UpdateByColumn is not null && !string.IsNullOrWhiteSpace(updatedBy))
            {
                sets.Add($"{BaseColumn(meta.UpdateByColumn)} = @__updatedBy");
                parameters["@__updatedBy"] = updatedBy;
            }

            var conditions = new List<string> { $"{BaseColumn(key)} = @__id" };
            AppendTenantCondition(meta, allowedCompanyIds, conditions, parameters);

            string sql = $"UPDATE {meta.EscapedTable} SET {string.Join(", ", sets)} WHERE {string.Join(" AND ", conditions)}";
            return new SqlGeneratedCommand(sql, parameters);
        }

        /// <inheritdoc />
        public SqlGeneratedCommand BuildHardDelete(Type entityType, object id, IReadOnlyCollection<string>? allowedCompanyIds = null)
        {
            if (id is null) throw new ArgumentNullException(nameof(id));
            SqlEntityMetadata meta = SqlEntityMetadataCache.GetOrAdd(entityType);
            SqlColumnMetadata key = RequireKey(meta);

            var parameters = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["@__id"] = id };
            var conditions = new List<string> { $"{BaseColumn(key)} = @__id" };
            AppendTenantCondition(meta, allowedCompanyIds, conditions, parameters);

            string sql = $"DELETE FROM {meta.EscapedTable} WHERE {string.Join(" AND ", conditions)}";
            return new SqlGeneratedCommand(sql, parameters);
        }

        /// <inheritdoc />
        public SqlGeneratedCommand BuildStoredProcedure(string procedureName, object? parameters = null, string schema = "dbo")
        {
            if (string.IsNullOrWhiteSpace(procedureName))
                throw new ArgumentException("Tên Stored Procedure không được để trống.", nameof(procedureName));

            string escapedProc = procedureName.Contains('.')
                ? string.Join(".", procedureName.Split('.').Select(SqlEntityMetadata.EscapePart))
                : $"{SqlEntityMetadata.EscapePart(schema)}.{SqlEntityMetadata.EscapePart(procedureName)}";

            var paramDict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            var assignments = new List<string>();

            if (parameters is IDictionary<string, object?> dict)
            {
                foreach (var kv in dict)
                {
                    string cleanKey = kv.Key.Trim().TrimStart('@');
                    SqlEntityMetadata.EscapePart(cleanKey);
                    string pName = "@" + cleanKey;
                    paramDict[pName] = kv.Value;
                    assignments.Add($"{pName} = {pName}");
                }
            }
            else if (parameters is not null)
            {
                PropertyInfo[] props = parameters.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Where(p => p.CanRead && p.GetIndexParameters().Length == 0 && p.GetCustomAttribute<SqlIgnoreAttribute>(true) is null)
                    .ToArray();

                foreach (PropertyInfo prop in props)
                {
                    SqlColumnAttribute? colAttr = prop.GetCustomAttribute<SqlColumnAttribute>(true);
                    string cleanKey = (colAttr?.Name ?? prop.Name).Trim().TrimStart('@');
                    SqlEntityMetadata.EscapePart(cleanKey);
                    string pName = "@" + cleanKey;
                    // Sửa: Giữ kiểu khai báo của tham số thủ tục khi giá trị là null.
                    paramDict[pName] = TypedValue(pName, prop.GetValue(parameters), prop.PropertyType);
                    assignments.Add($"{pName} = {pName}");
                }
            }

            string sql = assignments.Count == 0
                ? $"EXEC {escapedProc}"
                : $"EXEC {escapedProc} {string.Join(", ", assignments)}";

            return new SqlGeneratedCommand(sql, paramDict);
        }

        private static string BuildWhereClause(SqlEntityMetadata meta, SqlQueryFilter? filter, Dictionary<string, object?> parameters)
        {
            var conditions = new List<string>();
            int paramIndex = 0;

            if (meta.SoftDeleteColumn is not null && filter?.IncludeDeleted != true)
                conditions.Add($"{SourceColumn(meta.SoftDeleteColumn, filter?.UseView == true && meta.EscapedView is not null)} = 0");

            if (filter is not null)
            {
                // Sửa: Dùng đúng cột công ty của bảng hoặc View đang truy vấn.
                AppendTenantCondition(meta, filter.AllowedCompanyIds, conditions, parameters, filter.UseView && meta.EscapedView is not null);

                foreach (var kv in filter.Equals)
                {
                    SqlColumnMetadata col = meta.ResolveColumn(kv.Key);
                    if (kv.Value is null)
                    {
                        conditions.Add($"{SourceColumn(col, filter?.UseView == true && meta.EscapedView is not null)} IS NULL");
                    }
                    else
                    {
                        string pName = $"@w{paramIndex++}";
                        conditions.Add($"{SourceColumn(col, filter?.UseView == true && meta.EscapedView is not null)} = {pName}");
                        parameters[pName] = kv.Value;
                    }
                }

                foreach (var kv in filter.Contains)
                {
                    if (string.IsNullOrWhiteSpace(kv.Value)) continue;
                    SqlColumnMetadata col = meta.ResolveColumn(kv.Key);
                    string pName = $"@w{paramIndex++}";
                    conditions.Add($"{SourceColumn(col, filter?.UseView == true && meta.EscapedView is not null)} LIKE {pName}");
                    parameters[pName] = $"%{kv.Value.Trim()}%";
                }

                foreach (var kv in filter.GreaterThanOrEqual)
                {
                    SqlColumnMetadata col = meta.ResolveColumn(kv.Key);
                    string pName = $"@w{paramIndex++}";
                    conditions.Add($"{SourceColumn(col, filter?.UseView == true && meta.EscapedView is not null)} >= {pName}");
                    // Sửa: Giữ kiểu cột nếu điều kiện lọc nhận giá trị null.
                    parameters[pName] = TypedValue(pName, kv.Value, col.Property.PropertyType);
                }

                foreach (var kv in filter.LessThanOrEqual)
                {
                    SqlColumnMetadata col = meta.ResolveColumn(kv.Key);
                    string pName = $"@w{paramIndex++}";
                    conditions.Add($"{SourceColumn(col, filter?.UseView == true && meta.EscapedView is not null)} <= {pName}");
                    // Sửa: Giữ kiểu cột nếu điều kiện lọc nhận giá trị null.
                    parameters[pName] = TypedValue(pName, kv.Value, col.Property.PropertyType);
                }

                if (!string.IsNullOrWhiteSpace(filter.SearchKeyword) && filter.SearchColumns.Count > 0)
                {
                    string pName = $"@w{paramIndex++}";
                    parameters[pName] = $"%{filter.SearchKeyword.Trim()}%";
                    var orParts = new List<string>(filter.SearchColumns.Count);
                    foreach (string colName in filter.SearchColumns)
                    {
                        SqlColumnMetadata col = meta.ResolveColumn(colName);
                        orParts.Add($"{SourceColumn(col, filter?.UseView == true && meta.EscapedView is not null)} LIKE {pName}");
                    }
                    conditions.Add($"({string.Join(" OR ", orParts)})");
                }
            }

            return string.Join(" AND ", conditions);
        }

        // Sửa: Nhận thêm thông tin nguồn đọc để lọc đúng cột công ty trên bảng hoặc View.
        private static void AppendTenantCondition(
            SqlEntityMetadata meta,
            IReadOnlyCollection<string>? allowedCompanyIds,
            List<string> conditions,
            Dictionary<string, object?> parameters,
            bool useView = false)
        {
            if (meta.TenantColumn is null || allowedCompanyIds is null)
                return;

            // Sửa: Cột công ty chỉ có trên View thì không lọc khi đọc/ghi bảng gốc (bảng gốc không có cột này); nơi gọi phải kiểm tra công ty qua bản ghi cha.
            if (meta.TenantColumn.IsViewOnly && !useView)
                return;

            // Bảo mật mặc định đóng (fail-closed): nếu danh sách công ty được phép rỗng thì chặn toàn bộ dữ liệu.
            string[] distinct = allowedCompanyIds
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (distinct.Length == 0)
            {
                conditions.Add("1 = 0");
                return;
            }

            var inParams = new List<string>(distinct.Length);
            for (int i = 0; i < distinct.Length; i++)
            {
                string pName = $"@__cmp{i}";
                inParams.Add(pName);
                parameters[pName] = distinct[i];
            }

            conditions.Add($"{SourceColumn(meta.TenantColumn, useView)} IN ({string.Join(", ", inParams)})");
        }

        // Thêm mới: Chỉ bọc giá trị null để giữ nguyên nội dung từ điển đối với các giá trị không null.
        private static object TypedValue(string name, object? value, Type declaredType)
            => value is null || value == DBNull.Value
                ? new SqlServerParameter(name, DBNull.Value, declaredType)
                : value;

        // Thêm mới: Lấy tên cột thực tế trên bảng gốc nếu thuộc tính khai báo tên khác với View.
        private static string BaseColumn(SqlColumnMetadata col)
            => col.TableColumnName ?? col.EscapedColumnName;

        // Thêm mới: Chọn tên cột theo nguồn dữ liệu đang truy vấn.
        private static string SourceColumn(SqlColumnMetadata col, bool useView)
            => useView ? col.EscapedColumnName : BaseColumn(col);

        // Thêm mới: Trả NULL cho cột chỉ có trong View khi đọc bảng gốc, và đổi bí danh để ObjectMapper đọc đúng thuộc tính.
        private static string SelectColumn(SqlColumnMetadata col, bool useView)
        {
            string propertyAlias = SqlEntityMetadata.EscapePart(col.PropertyName);
            if (!useView && col.IsViewOnly)
                return $"NULL AS {propertyAlias}";

            string source = SourceColumn(col, useView);
            string actualName = source.Substring(1, source.Length - 2);
            if (col.TableColumnName is not null || (!string.Equals(actualName, col.PropertyName, StringComparison.OrdinalIgnoreCase)
                                                   && col.Property.GetCustomAttribute<SqlColumnAttribute>(true) is not null))
                return $"{source} AS {propertyAlias}";
            return source;
        }

        private static SqlColumnMetadata RequireKey(SqlEntityMetadata meta)
            => meta.KeyColumn ?? throw new InvalidOperationException($"Thực thể '{meta.EntityType.Name}' chưa khai báo khóa chính [SqlKey] hoặc cột Id.");
    }
}
