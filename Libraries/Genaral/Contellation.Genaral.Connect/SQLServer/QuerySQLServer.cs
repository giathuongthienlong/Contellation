using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace Contellation.Genaral.Connect.SQLServer
{
    /// <summary>
    /// Tự sinh câu lệnh SQL Server (SELECT / INSERT / UPDATE / DELETE / EXEC) từ một object (entity).
    /// Tên bảng lấy theo tên kiểu (bỏ tiền tố <c>In_</c> / <c>En_</c>), tên cột lấy theo tên property.
    /// </summary>
    /// <remarks>
    /// <para>- Chỉ property public có cả get và set mới được dùng.</para>
    /// <para>- Property có giá trị <c>null</c> hoặc chuỗi rỗng bị bỏ qua (không vào INSERT / UPDATE / WHERE). Muốn đặt cột về NULL khi UPDATE, dùng tham số <c>_nullColumns</c> của <c>BuildUpdate</c>.</para>
    /// <para>- Property kiểu không nullable khai báo trực tiếp trên <c>T</c> (<c>int</c>, <c>bool</c>, <c>DateTime</c>, ...) luôn có giá trị (0, false, 0001-01-01) nên luôn được đưa vào câu lệnh. Dùng kiểu nullable (<c>int?</c>, <c>DateTime?</c>, <c>bool?</c>) cho cột tùy chọn.</para>
    /// <para>- Nếu <c>T</c> là interface, lấy cả property thừa kế từ interface cha (ví dụ <c>CreateTime</c>, <c>IsDelete</c> của <c>In_Base</c>). Property của chính <c>T</c> đứng trước nên khóa chính mặc định vẫn là property đầu tiên của <c>T</c>, không phải của interface cha.</para>
    /// <para>- Property thừa kế từ interface cha mà đang mang giá trị mặc định của kiểu không nullable (<c>false</c>, <c>0</c>, <c>0001-01-01</c>, <c>Guid</c> rỗng, ...) được coi là chưa gán và bị bỏ qua trong INSERT / UPDATE / WHERE. Nhờ vậy <c>BuildSelect</c> với <c>In_ShipLine</c> không tự thêm <c>WHERE [IsDelete] = 0</c>. Muốn lọc hoặc gán đúng giá trị mặc định đó: dùng kiểu nullable, hoặc dùng lớp cụ thể (<c>En_ShipLine</c>) — với lớp, hành vi cũ không đổi.</para>
    /// <para>- Giá trị được ghép thẳng vào câu SQL (chuỗi được escape dấu <c>'</c>), không dùng tham số. Chỉ dùng với dữ liệu tin cậy.</para>
    /// </remarks>
    public static class QuerySQLServer
    {
        /// <summary>
        /// Các tiền tố mặc định được bỏ khỏi tên kiểu khi lấy tên bảng (interface <c>In_</c>, entity <c>En_</c>).
        /// </summary>
        private static readonly string[] DefaultTablePrefixes = { "In_", "En_" };

        /// <summary>
        /// Sinh câu SELECT, hỗ trợ TOP, chọn cột, JOIN, WHERE (từ entity), ORDER BY và phân trang OFFSET / FETCH.
        /// </summary>
        /// <typeparam name="T"> Kiểu entity, dùng để lấy tên bảng và danh sách cột điều kiện. </typeparam>
        /// <param name="_whereEntity"> Entity chứa điều kiện: mỗi property có giá trị thành <c>[Cột] = giá trị</c>, nối bằng AND. Null thì không có WHERE. </param>
        /// <param name="_tableName"> Tên bảng. Null thì lấy theo <see cref="GetTableName"/>. Có thể kèm schema (<c>"dbo.DA"</c>). </param>
        /// <param name="_columns"> Các cột cần lấy. Null hoặc rỗng thì lấy <c>*</c>. Tên cột tự được bọc <c>[ ]</c>; mục bắt đầu bằng <c>[</c> hoặc là <c>*</c> được giữ nguyên. </param>
        /// <param name="_top"> Số dòng đầu cần lấy (TOP). Bị bỏ qua khi có phân trang. </param>
        /// <param name="_joins"> Đoạn JOIN viết sẵn, được nối sau FROM. </param>
        /// <param name="_orderBy"> Nội dung ORDER BY viết sẵn, không kèm chữ <c>ORDER BY</c>. </param>
        /// <param name="_pageNumber"> Số trang, bắt đầu từ 1 (dùng cùng <paramref name="_pageSize"/>). </param>
        /// <param name="_pageSize"> Số dòng mỗi trang. </param>
        /// <returns> Câu lệnh SELECT hoàn chỉnh. </returns>
        /// <exception cref="ArgumentException"> Có phân trang nhưng không truyền <paramref name="_orderBy"/>. </exception>
        /// <example>
        /// <code>
        /// var condition = new En_DA { CO_DACode = "test", Status = 1 };
        /// string sql = QuerySQLServer.BuildSelect(condition);
        /// // SELECT * FROM [DA] WHERE [CO_DACode] = N'test' AND [Status] = 1
        ///
        /// string paged = QuerySQLServer.BuildSelect(condition, _orderBy: "[CO_DACode] ASC", _pageNumber: 2, _pageSize: 20);
        /// // ... ORDER BY [CO_DACode] ASC OFFSET 20 ROWS FETCH NEXT 20 ROWS ONLY
        /// </code>
        /// </example>
        public static string BuildSelect<T>(
            T? _whereEntity = default,
            string? _tableName = null,
            IEnumerable<string>? _columns = null,
            int? _top = null,
            string? _joins = null,           // ví dụ: "INNER JOIN [OtherTable] ot ON ot.Id = t.Id"
            string? _orderBy = null,         // ví dụ: "[UpdateTime] DESC, [CO_DACode] ASC"
            int? _pageNumber = null,         // Trang bắt đầu từ 1
            int? _pageSize = null            // Số dòng mỗi trang
            )
        {
            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            string selectPart = (_columns != null && _columns.Any())
                ? string.Join(", ", _columns.Select(QuoteColumn))
                : "*";

            // Phân trang chỉ có hiệu lực khi có đủ số trang và số dòng mỗi trang (đều > 0)
            bool usePaging = _pageNumber.HasValue && _pageSize.HasValue && _pageNumber > 0 && _pageSize > 0;

            var sb = new StringBuilder();
            sb.Append("SELECT ");

            // TOP chỉ dùng khi không phân trang
            if (_top.HasValue && _top.Value > 0 && !usePaging)
                sb.Append($"TOP ({_top.Value}) ");

            sb.Append(selectPart);
            sb.Append($" FROM {QuoteTable(_tableName)}");

            if (!string.IsNullOrWhiteSpace(_joins))
            {
                sb.Append(" ");
                sb.Append(_joins.Trim());
            }

            if (_whereEntity != null)
            {
                var whereClauses = BuildWhereClauses(_whereEntity, properties, typeof(T));
                if (whereClauses.Count > 0)
                {
                    sb.Append(" WHERE ");
                    sb.Append(string.Join(" AND ", whereClauses));
                }
            }

            // ORDER BY bắt buộc khi dùng phân trang
            if (usePaging)
            {
                if (string.IsNullOrWhiteSpace(_orderBy))
                    throw new ArgumentException("Khi dùng phân trang bắt buộc phải có orderBy.");

                sb.Append(" ORDER BY ");
                sb.Append(_orderBy.Trim());

                long offset = ((long)_pageNumber!.Value - 1) * _pageSize!.Value;
                sb.Append($" OFFSET {offset} ROWS FETCH NEXT {_pageSize.Value} ROWS ONLY");
            }
            else if (!string.IsNullOrWhiteSpace(_orderBy))
            {
                sb.Append(" ORDER BY ");
                sb.Append(_orderBy.Trim());
            }

            return sb.ToString();
        }

        /// <summary>
        /// Sinh câu <c>INSERT ... VALUES</c> từ các property có giá trị của entity.
        /// </summary>
        /// <typeparam name="T"> Kiểu entity, dùng để lấy tên bảng và danh sách cột. </typeparam>
        /// <param name="_entity"> Entity cần thêm. Property null hoặc chuỗi rỗng bị bỏ qua. </param>
        /// <param name="_tableName"> Tên bảng. Null thì lấy theo <see cref="GetTableName"/>. </param>
        /// <param name="_outputClause"> Mệnh đề OUTPUT viết sẵn, được chèn trước VALUES. </param>
        /// <returns> Câu lệnh INSERT hoàn chỉnh. </returns>
        /// <exception cref="ArgumentNullException"> <paramref name="_entity"/> là null. </exception>
        /// <exception cref="InvalidOperationException"> Không có cột nào có giá trị để insert. </exception>
        /// <example>
        /// <code>
        /// string sql = QuerySQLServer.BuildInsert(new En_DA { CO_DACode = "test", Status = 1 });
        /// // INSERT INTO [DA] ([CO_DACode], [Status])
        /// // VALUES (N'test', 1)
        ///
        /// string withOutput = QuerySQLServer.BuildInsert(entity, _outputClause: "OUTPUT INSERTED.Id");
        /// </code>
        /// </example>
        public static string BuildInsert<T>(
            T _entity,
            string? _tableName = null,
            string? _outputClause = null     // ví dụ: "OUTPUT INSERTED.Id, INSERTED.CO_DACode"
            )
        {
            if (_entity == null) throw new ArgumentNullException(nameof(_entity));

            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            var columns = new List<string>();
            var values = new List<string>();

            foreach (var prop in properties)
            {
                var value = prop.GetValue(_entity);
                if (!HasAssignedValue(value, prop, typeof(T))) continue;

                columns.Add($"[{prop.Name}]");
                values.Add(FormatValue(value));
            }

            if (columns.Count == 0)
                throw new InvalidOperationException("Không có cột nào để insert.");

            var sb = new StringBuilder();
            sb.Append($"INSERT INTO {QuoteTable(_tableName)} ({string.Join(", ", columns)})");

            if (!string.IsNullOrWhiteSpace(_outputClause))
            {
                sb.AppendLine();
                sb.Append(_outputClause.Trim());
            }

            sb.AppendLine();
            sb.Append($"VALUES ({string.Join(", ", values)})");

            return sb.ToString();
        }

        /// <summary>
        /// Sinh câu <c>INSERT ... SELECT</c>: chèn vào bảng đích các dòng lấy từ bảng nguồn.
        /// Danh sách cột đích là các property có giá trị của <paramref name="_entity"/>.
        /// </summary>
        /// <typeparam name="T"> Kiểu entity, dùng để lấy tên bảng đích và danh sách cột. </typeparam>
        /// <param name="_entity"> Entity xác định các cột đích (chỉ property có giá trị được tính, giá trị của chúng không được dùng). </param>
        /// <param name="_sourceTable"> Tên bảng nguồn (có thể kèm schema). Không được để trống. </param>
        /// <param name="_whereEntity"> Entity chứa điều kiện WHERE trên bảng nguồn. Null thì không có WHERE. </param>
        /// <param name="_tableName"> Tên bảng đích. Null thì lấy theo <see cref="GetTableName"/>. </param>
        /// <param name="_selectColumns">
        /// Biểu thức SELECT tương ứng với từng cột đích, theo đúng thứ tự và số lượng. Được dùng nguyên văn
        /// (có thể là tên cột, hằng số hay hàm như <c>GETDATE()</c>), nên cột có khoảng trắng hoặc trùng từ khóa phải tự bọc <c>[ ]</c>.
        /// Null hoặc rỗng thì lấy chính các cột đích từ bảng nguồn.
        /// </param>
        /// <param name="_outputClause"> Mệnh đề OUTPUT viết sẵn. </param>
        /// <returns> Câu lệnh INSERT ... SELECT hoàn chỉnh. </returns>
        /// <exception cref="ArgumentNullException"> <paramref name="_entity"/> là null. </exception>
        /// <exception cref="ArgumentException"> <paramref name="_sourceTable"/> trống, hoặc số biểu thức trong <paramref name="_selectColumns"/> khác số cột đích. </exception>
        /// <exception cref="InvalidOperationException"> Không có cột nào có giá trị để insert. </exception>
        /// <example>
        /// <code>
        /// var target = new En_DA { CO_DACode = "x", Status = 1 };
        /// string sql = QuerySQLServer.BuildInsertSelect(target, "CO_DA_Temp", new En_DA { Status = 1 });
        /// // INSERT INTO [DA] ([CO_DACode], [Status])
        /// // SELECT [CO_DACode], [Status]
        /// // FROM [CO_DA_Temp]
        /// // WHERE [Status] = 1
        /// </code>
        /// </example>
        public static string BuildInsertSelect<T>(
            T _entity,
            string _sourceTable,
            T? _whereEntity = default,
            string? _tableName = null,
            IEnumerable<string>? _selectColumns = null,
            string? _outputClause = null
            )
        {
            if (_entity == null) throw new ArgumentNullException(nameof(_entity));
            if (string.IsNullOrWhiteSpace(_sourceTable))
                throw new ArgumentException($"{nameof(_sourceTable)} không được để trống.");

            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            var targetColumns = properties.Where(p => HasAssignedValue(p.GetValue(_entity), p, typeof(T)))
                .Select(p => $"[{p.Name}]").ToList();

            if (targetColumns.Count == 0)
                throw new InvalidOperationException("Không có cột nào để insert.");

            var selectList = _selectColumns?.ToList();
            if (selectList != null && selectList.Count > 0 && selectList.Count != targetColumns.Count)
                throw new ArgumentException(
                    $"Số biểu thức trong {nameof(_selectColumns)} ({selectList.Count}) phải bằng số cột đích ({targetColumns.Count}).",
                    nameof(_selectColumns));

            string selectPart = (selectList != null && selectList.Count > 0)
                ? string.Join(", ", selectList)
                : string.Join(", ", targetColumns);

            var sb = new StringBuilder();
            sb.Append($"INSERT INTO {QuoteTable(_tableName)} ({string.Join(", ", targetColumns)})");

            if (!string.IsNullOrWhiteSpace(_outputClause))
            {
                sb.AppendLine();
                sb.Append(_outputClause.Trim());
            }

            sb.AppendLine();
            sb.Append($"SELECT {selectPart}");
            sb.AppendLine();
            sb.Append($"FROM {QuoteTable(_sourceTable)}");

            if (_whereEntity != null)
            {
                var whereClauses = BuildWhereClauses(_whereEntity, properties, typeof(T));
                if (whereClauses.Count > 0)
                {
                    sb.AppendLine();
                    sb.Append("WHERE ");
                    sb.Append(string.Join(" AND ", whereClauses));
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// Sinh câu UPDATE theo khóa chính. Các property có giá trị được đặt vào SET; cột nào liệt kê trong
        /// <paramref name="_nullColumns"/> sẽ được đặt về <c>NULL</c> (cách duy nhất để UPDATE một cột về NULL).
        /// </summary>
        /// <typeparam name="T"> Kiểu entity, dùng để lấy tên bảng và danh sách cột. </typeparam>
        /// <param name="_entity"> Entity chứa giá trị mới và giá trị khóa chính. </param>
        /// <param name="_primaryKey">
        /// Tên property khóa chính. Null thì mặc định lấy property ĐẦU TIÊN của kiểu — nên luôn truyền tên khóa chính
        /// cho chắc chắn, vì thứ tự property do reflection trả về.
        /// </param>
        /// <param name="_tableName"> Tên bảng. Null thì lấy theo <see cref="GetTableName"/>. </param>
        /// <param name="_outputClause"> Mệnh đề OUTPUT viết sẵn, được chèn trước WHERE. </param>
        /// <param name="_nullColumns">
        /// Tên các property (cột) cần đặt về NULL, không phân biệt hoa thường, có thể viết dạng <c>"[Cột]"</c>.
        /// Cột này bị ưu tiên hơn giá trị hiện có trong entity. Null hoặc rỗng thì không có cột nào bị đặt NULL.
        /// </param>
        /// <returns> Câu lệnh UPDATE hoàn chỉnh. </returns>
        /// <exception cref="ArgumentNullException"> <paramref name="_entity"/> là null. </exception>
        /// <exception cref="ArgumentException"> Không tìm thấy khóa chính; hoặc <paramref name="_nullColumns"/> chứa tên trống, tên không tồn tại, hay chính khóa chính. </exception>
        /// <exception cref="InvalidOperationException"> Giá trị khóa chính null hoặc rỗng, hoặc không có cột nào để update. </exception>
        /// <example>
        /// <code>
        /// var entity = new En_DA { CO_DACode = "test", Name = "Tên mới", Note = null };
        ///
        /// string sql1 = QuerySQLServer.BuildUpdate(entity, "CO_DACode");
        /// // UPDATE [DA] SET [Name] = N'Tên mới' WHERE [CO_DACode] = N'test'
        ///
        /// // Đặt cột Note về NULL
        /// string sql2 = QuerySQLServer.BuildUpdate(entity, "CO_DACode", _nullColumns: new[] { "Note" });
        /// // UPDATE [DA] SET [Name] = N'Tên mới', [Note] = NULL WHERE [CO_DACode] = N'test'
        /// </code>
        /// </example>
        public static string BuildUpdate<T>(
            T _entity,
            string? _primaryKey = null,
            string? _tableName = null,
            string? _outputClause = null,
            IEnumerable<string>? _nullColumns = null
            )
        {
            if (_entity == null) throw new ArgumentNullException(nameof(_entity));

            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            _primaryKey ??= properties.FirstOrDefault()?.Name
                           ?? throw new InvalidOperationException("Không tìm thấy property nào.");

            var pkProp = FindProperty(properties, _primaryKey)
                ?? throw new ArgumentException($"Không tìm thấy property khóa chính '{_primaryKey}'.", nameof(_primaryKey));

            var pkValue = pkProp.GetValue(_entity);
            if (IsNullOrEmpty(pkValue))
                throw new InvalidOperationException($"Giá trị khóa chính '{_primaryKey}' bị null hoặc rỗng.");

            var setClauses = BuildSetClauses(_entity, properties, _nullColumns, pkProp.Name, typeof(T));

            if (setClauses.Count == 0)
                throw new InvalidOperationException("Không có cột nào để update.");

            var sb = new StringBuilder();
            sb.Append($"UPDATE {QuoteTable(_tableName)} SET {string.Join(", ", setClauses)}");

            if (!string.IsNullOrWhiteSpace(_outputClause))
            {
                sb.AppendLine();
                sb.Append(_outputClause.Trim());
            }

            sb.Append($" WHERE [{pkProp.Name}] = {FormatValue(pkValue)}");

            return sb.ToString();
        }

        /// <summary>
        /// Sinh câu UPDATE theo điều kiện: các property có giá trị của <paramref name="_entity"/> vào SET,
        /// các property có giá trị của <paramref name="_whereEntity"/> vào WHERE (nối bằng AND).
        /// Cột liệt kê trong <paramref name="_nullColumns"/> được đặt về <c>NULL</c>.
        /// </summary>
        /// <typeparam name="T"> Kiểu entity, dùng để lấy tên bảng và danh sách cột. </typeparam>
        /// <param name="_entity"> Entity chứa giá trị mới. </param>
        /// <param name="_whereEntity"> Entity chứa điều kiện WHERE (bắt buộc có ít nhất một property có giá trị). </param>
        /// <param name="_tableName"> Tên bảng. Null thì lấy theo <see cref="GetTableName"/>. </param>
        /// <param name="_outputClause"> Mệnh đề OUTPUT viết sẵn, được chèn trước WHERE. </param>
        /// <param name="_nullColumns">
        /// Tên các property (cột) cần đặt về NULL, không phân biệt hoa thường, có thể viết dạng <c>"[Cột]"</c>.
        /// Cột này bị ưu tiên hơn giá trị hiện có trong entity. Null hoặc rỗng thì không có cột nào bị đặt NULL.
        /// </param>
        /// <returns> Câu lệnh UPDATE hoàn chỉnh. </returns>
        /// <exception cref="ArgumentNullException"> <paramref name="_entity"/> hoặc <paramref name="_whereEntity"/> là null. </exception>
        /// <exception cref="ArgumentException"> <paramref name="_nullColumns"/> chứa tên trống hoặc tên không tồn tại. </exception>
        /// <exception cref="InvalidOperationException"> Không có cột nào để update, hoặc không có điều kiện WHERE nào. </exception>
        /// <example>
        /// <code>
        /// var set = new En_DA { Status = 2, Note = null };
        /// var where = new En_DA { CO_DACode = "test" };
        ///
        /// string sql = QuerySQLServer.BuildUpdate(set, where, _nullColumns: new[] { "Note" });
        /// // UPDATE [DA] SET [Note] = NULL, [Status] = 2 WHERE [CO_DACode] = N'test'
        /// </code>
        /// </example>
        public static string BuildUpdate<T>(
            T _entity,
            T _whereEntity,
            string? _tableName = null,
            string? _outputClause = null,
            IEnumerable<string>? _nullColumns = null)
        {
            if (_entity == null) throw new ArgumentNullException(nameof(_entity));
            if (_whereEntity == null) throw new ArgumentNullException(nameof(_whereEntity));

            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            var setClauses = BuildSetClauses(_entity, properties, _nullColumns, null, typeof(T));

            if (setClauses.Count == 0)
                throw new InvalidOperationException("Không có cột nào để update.");

            var whereClauses = BuildWhereClauses(_whereEntity, properties, typeof(T));
            if (whereClauses.Count == 0)
                throw new InvalidOperationException("Không có điều kiện WHERE nào.");

            var sb = new StringBuilder();
            sb.Append($"UPDATE {QuoteTable(_tableName)} SET {string.Join(", ", setClauses)}");

            if (!string.IsNullOrWhiteSpace(_outputClause))
            {
                sb.AppendLine();
                sb.Append(_outputClause.Trim());
            }

            sb.Append($" WHERE {string.Join(" AND ", whereClauses)}");

            return sb.ToString();
        }

        /// <summary>
        /// Sinh câu DELETE theo khóa chính của một entity.
        /// </summary>
        /// <typeparam name="T"> Kiểu entity, dùng để lấy tên bảng và danh sách cột. </typeparam>
        /// <param name="entity"> Entity chứa giá trị khóa chính của dòng cần xóa. </param>
        /// <param name="primaryKey">
        /// Tên property khóa chính. Null thì mặc định lấy property ĐẦU TIÊN của kiểu — nên luôn truyền tên khóa chính
        /// cho chắc chắn, vì thứ tự property do reflection trả về.
        /// </param>
        /// <param name="tableName"> Tên bảng. Null thì lấy theo <see cref="GetTableName"/>. </param>
        /// <param name="outputClause"> Mệnh đề OUTPUT viết sẵn, được chèn trước WHERE. </param>
        /// <returns> Câu lệnh DELETE hoàn chỉnh. </returns>
        /// <exception cref="ArgumentNullException"> <paramref name="entity"/> là null. </exception>
        /// <exception cref="ArgumentException"> Không tìm thấy property khóa chính. </exception>
        /// <exception cref="InvalidOperationException"> Giá trị khóa chính null hoặc rỗng. </exception>
        /// <example>
        /// <code>
        /// string sql = QuerySQLServer.BuildDelete(new En_DA { CO_DACode = "test" }, "CO_DACode");
        /// // DELETE FROM [DA] WHERE [CO_DACode] = N'test'
        /// </code>
        /// </example>
        public static string BuildDelete<T>(
            T entity,
            string? primaryKey = null,
            string? tableName = null,
            string? outputClause = null
            )
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));

            tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            primaryKey ??= properties.FirstOrDefault()?.Name
                           ?? throw new InvalidOperationException("Không tìm thấy property nào.");

            var pkProp = FindProperty(properties, primaryKey);

            if (pkProp == null)
                throw new ArgumentException($"Không tìm thấy property khóa chính '{primaryKey}'.");

            var pkValue = pkProp.GetValue(entity);
            if (IsNullOrEmpty(pkValue))
                throw new InvalidOperationException($"Giá trị khóa chính '{primaryKey}' bị null hoặc rỗng.");

            var sb = new StringBuilder();
            sb.Append($"DELETE FROM {QuoteTable(tableName)}");

            if (!string.IsNullOrWhiteSpace(outputClause))
            {
                sb.AppendLine();
                sb.Append(outputClause.Trim());
            }

            sb.Append($" WHERE [{pkProp.Name}] = {FormatValue(pkValue)}");

            return sb.ToString();
        }

        /// <summary>
        /// Sinh câu DELETE theo điều kiện lấy từ các property có giá trị của một entity (nối bằng AND).
        /// Từ chối chạy khi không có điều kiện nào, để tránh xóa cả bảng.
        /// </summary>
        /// <typeparam name="T"> Kiểu entity, dùng để lấy tên bảng và danh sách cột. </typeparam>
        /// <param name="_whereEntity"> Entity chứa điều kiện (bắt buộc có ít nhất một property có giá trị). </param>
        /// <param name="_tableName"> Tên bảng. Null thì lấy theo <see cref="GetTableName"/>. </param>
        /// <param name="_outputClause"> Mệnh đề OUTPUT viết sẵn, được chèn trước WHERE. </param>
        /// <returns> Câu lệnh DELETE hoàn chỉnh. </returns>
        /// <exception cref="ArgumentNullException"> <paramref name="_whereEntity"/> là null. </exception>
        /// <exception cref="InvalidOperationException"> Không có điều kiện WHERE nào. </exception>
        /// <example>
        /// <code>
        /// string sql = QuerySQLServer.BuildDeleteByCondition(new En_DA { Status = 0 });
        /// // DELETE FROM [DA] WHERE [Status] = 0
        /// </code>
        /// </example>
        public static string BuildDeleteByCondition<T>(
            T _whereEntity,
            string? _tableName = null,
            string? _outputClause = null
            )
        {
            if (_whereEntity == null) throw new ArgumentNullException(nameof(_whereEntity));

            _tableName ??= GetTableName(typeof(T));
            var properties = GetWritableProperties(typeof(T));

            var whereClauses = BuildWhereClauses(_whereEntity, properties, typeof(T));
            if (whereClauses.Count == 0)
                throw new InvalidOperationException("Không có điều kiện WHERE nào (tránh xóa toàn bộ bảng).");

            var sb = new StringBuilder();
            sb.Append($"DELETE FROM {QuoteTable(_tableName)}");

            if (!string.IsNullOrWhiteSpace(_outputClause))
            {
                sb.AppendLine();
                sb.Append(_outputClause.Trim());
            }

            sb.Append($" WHERE {string.Join(" AND ", whereClauses)}");

            return sb.ToString();
        }

        /// <summary>
        /// Sinh câu <c>EXEC</c> gọi stored procedure, mỗi property của object tham số thành một <c>@Tham_số = giá trị</c>.
        /// Giá trị null hoặc chuỗi rỗng được đổi thành <c>NULL</c>.
        /// </summary>
        /// <param name="_spName"> Tên stored procedure (được dùng nguyên văn). </param>
        /// <param name="_parameters"> Object chứa tham số (thường là kiểu ẩn danh); property đọc được thành tham số. Null thì gọi không tham số. </param>
        /// <returns> Câu lệnh EXEC hoàn chỉnh. </returns>
        /// <exception cref="ArgumentException"> <paramref name="_spName"/> trống. </exception>
        /// <example>
        /// <code>
        /// string sql = QuerySQLServer.BuildExecute("usp_UpdateCO_DA", new { CO_DACode = "test", UserName = "admin", IsActive = 1 });
        /// // EXEC usp_UpdateCO_DA @CO_DACode = N'test', @UserName = N'admin', @IsActive = 1
        /// </code>
        /// </example>
        public static string BuildExecute(
            string _spName,
            object? _parameters = null
            )
        {
            if (string.IsNullOrWhiteSpace(_spName))
                throw new ArgumentException("Tên stored procedure không được để trống.");

            if (_parameters == null) { return $"EXEC {_spName}"; }

            var props = _parameters.GetType()
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0);

            var paramList = new List<string>();

            foreach (var prop in props)
            {
                var value = prop.GetValue(_parameters);

                string paramName = prop.Name.StartsWith("@") ? prop.Name : "@" + prop.Name;

                // null hoặc string.Empty → NULL
                if (IsNullOrEmpty(value))
                {
                    paramList.Add($"{paramName} = NULL");
                }
                else
                {
                    paramList.Add($"{paramName} = {FormatValue(value)}");
                }
            }

            if (paramList.Count == 0)
                return $"EXEC {_spName}";

            return $"EXEC {_spName} {string.Join(", ", paramList)}";
        }

        /// <summary>
        /// Lấy tên bảng từ tên kiểu bằng cách bỏ tiền tố: <c>In_ShipLine</c> và <c>En_ShipLine</c> đều thành <c>ShipLine</c>.
        /// Hàm này cũng được <c>ExecBulkCopy</c> của <c>SqlExecute</c> dùng khi không truyền tên bảng đích.
        /// </summary>
        /// <param name="_type"> Kiểu cần lấy tên bảng. </param>
        /// <param name="_prefixes">
        /// Các tiền tố cần bỏ (không phân biệt hoa thường, chỉ bỏ tiền tố khớp đầu tiên). Không truyền thì dùng mặc định <c>In_</c> và <c>En_</c>.
        /// Tên kiểu không đổi nếu không khớp tiền tố nào, hoặc nếu bỏ tiền tố xong thì tên rỗng.
        /// </param>
        /// <returns> Tên bảng đã bỏ tiền tố. </returns>
        /// <exception cref="ArgumentNullException"> <paramref name="_type"/> là null. </exception>
        /// <example>
        /// <code>
        /// QuerySQLServer.GetTableName(typeof(En_DA));          // "DA"
        /// QuerySQLServer.GetTableName(typeof(In_ShipLine));    // "ShipLine"
        /// QuerySQLServer.GetTableName(typeof(Users));          // "Users"
        /// QuerySQLServer.GetTableName(typeof(Tbl_DA), "Tbl_"); // "DA"
        /// </code>
        /// </example>
        public static string GetTableName(Type _type, params string[] _prefixes)
        {
            if (_type == null) throw new ArgumentNullException(nameof(_type));

            var prefixes = (_prefixes == null || _prefixes.Length == 0) ? DefaultTablePrefixes : _prefixes;
            var name = _type.Name;

            foreach (var prefix in prefixes)
            {
                if (!string.IsNullOrEmpty(prefix)
                    && name.Length > prefix.Length
                    && name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return name.Substring(prefix.Length);
                }
            }

            return name;
        }

        // ==================== Helper ====================

        /// <summary>
        /// Dựng danh sách các câu <c>[Cột] = ...</c> cho mệnh đề SET: cột trong <paramref name="_nullColumns"/> thành <c>NULL</c>,
        /// các cột còn lại lấy từ property có giá trị.
        /// </summary>
        /// <param name="_entity"> Entity chứa giá trị. </param>
        /// <param name="_properties"> Danh sách property của kiểu entity. </param>
        /// <param name="_nullColumns"> Tên các cột cần đặt NULL (có thể null). </param>
        /// <param name="_excludeColumn"> Cột bị loại khỏi SET (khóa chính), hoặc null nếu không loại cột nào. </param>
        /// <param name="_declaredType"> Kiểu <c>T</c> lúc gọi (dùng để phân biệt property khai báo trên T với property thừa kế). </param>
        /// <returns> Danh sách mệnh đề SET theo đúng thứ tự property. </returns>
        private static List<string> BuildSetClauses(
            object _entity,
            PropertyInfo[] _properties,
            IEnumerable<string>? _nullColumns,
            string? _excludeColumn,
            Type _declaredType
            )
        {
            var nullSet = ResolveNullColumns(_properties, _nullColumns, _excludeColumn);
            var setClauses = new List<string>();

            foreach (var prop in _properties)
            {
                if (_excludeColumn != null && prop.Name.Equals(_excludeColumn, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (nullSet.Contains(prop.Name))
                {
                    setClauses.Add($"[{prop.Name}] = NULL");
                    continue;
                }

                var value = prop.GetValue(_entity);
                if (!HasAssignedValue(value, prop, _declaredType)) continue;

                setClauses.Add($"[{prop.Name}] = {FormatValue(value)}");
            }

            return setClauses;
        }

        /// <summary>
        /// Kiểm tra và chuẩn hóa danh sách cột cần đặt NULL thành tên property chính xác.
        /// </summary>
        /// <param name="_properties"> Danh sách property của kiểu entity. </param>
        /// <param name="_nullColumns"> Tên các cột cần đặt NULL (có thể null). </param>
        /// <param name="_primaryKey"> Tên khóa chính không được đặt NULL, hoặc null nếu không có. </param>
        /// <returns> Tập tên property (không phân biệt hoa thường); rỗng nếu <paramref name="_nullColumns"/> là null. </returns>
        /// <exception cref="ArgumentException"> Tên cột trống, không tồn tại, hoặc là khóa chính. </exception>
        private static HashSet<string> ResolveNullColumns(
            PropertyInfo[] _properties,
            IEnumerable<string>? _nullColumns,
            string? _primaryKey
            )
        {
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (_nullColumns == null) return result;

            foreach (var raw in _nullColumns)
            {
                var name = raw?.Trim().Trim('[', ']').Trim();
                if (string.IsNullOrEmpty(name))
                    throw new ArgumentException("Tên cột trong _nullColumns không được để trống.", nameof(_nullColumns));

                var prop = FindProperty(_properties, name)
                    ?? throw new ArgumentException($"Không tìm thấy cột '{name}' (trong _nullColumns) ở kiểu dữ liệu đang dùng.", nameof(_nullColumns));

                if (_primaryKey != null && prop.Name.Equals(_primaryKey, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException($"Không thể đặt khóa chính '{prop.Name}' về NULL.", nameof(_nullColumns));

                result.Add(prop.Name);
            }

            return result;
        }

        /// <summary>
        /// Tìm property theo tên, không phân biệt hoa thường.
        /// </summary>
        /// <param name="_properties"> Danh sách property để tìm. </param>
        /// <param name="_name"> Tên property cần tìm. </param>
        /// <returns> Property tìm được, hoặc null nếu không có. </returns>
        private static PropertyInfo? FindProperty(PropertyInfo[] _properties, string _name)
        {
            return _properties.FirstOrDefault(p => p.Name.Equals(_name, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Dựng danh sách điều kiện <c>[Cột] = giá trị</c> từ các property có giá trị của entity.
        /// </summary>
        /// <param name="_whereEntity"> Entity chứa điều kiện. </param>
        /// <param name="_properties"> Danh sách property của kiểu entity. </param>
        /// <param name="_declaredType"> Kiểu <c>T</c> lúc gọi (dùng để phân biệt property khai báo trên T với property thừa kế). </param>
        /// <returns> Danh sách điều kiện (rỗng nếu entity không có property nào có giá trị). </returns>
        private static List<string> BuildWhereClauses(
            object _whereEntity,
            PropertyInfo[] _properties,
            Type _declaredType
            )
        {
            var whereClauses = new List<string>();

            foreach (var prop in _properties)
            {
                var value = prop.GetValue(_whereEntity);
                if (!HasAssignedValue(value, prop, _declaredType)) continue;

                whereClauses.Add($"[{prop.Name}] = {FormatValue(value)}");
            }

            return whereClauses;
        }

        /// <summary>
        /// Lấy các property public có cả get và set (bỏ indexer) của một kiểu.
        /// Nếu <paramref name="_type"/> là interface, lấy thêm property thừa kế từ các interface cha
        /// (ví dụ <c>In_ShipLine</c> lấy cả <c>CreateTime</c>, <c>IsDelete</c> của <c>In_Base</c>).
        /// Trùng tên thì giữ property của kiểu gần nhất; property khai báo trên chính <paramref name="_type"/> đứng trước
        /// để khóa chính mặc định không bị đổi sang property của interface cha.
        /// </summary>
        /// <param name="_type"> Kiểu cần lấy property. </param>
        /// <returns> Mảng property dùng làm cột. </returns>
        private static PropertyInfo[] GetWritableProperties(Type _type)
        {
            if (_type.IsInterface)
                return GetInterfaceWritableProperties(_type);

            return _type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                       .Where(IsWritableProperty)
                       .ToArray();
        }

        /// <summary>
        /// Kiểm tra property có phải public, đọc-ghi được và không phải indexer hay không.
        /// </summary>
        /// <param name="_prop"> Property cần kiểm tra. </param>
        /// <returns> <c>true</c> nếu property được dùng làm cột. </returns>
        private static bool IsWritableProperty(PropertyInfo _prop)
        {
            return _prop.CanRead && _prop.CanWrite && _prop.GetIndexParameters().Length == 0;
        }

        /// <summary>
        /// Lấy property của một interface, gồm cả property thừa kế từ interface cha.
        /// Property khai báo trực tiếp trên <paramref name="_type"/> được thêm trước, sau đó mới đến
        /// các interface cha (sắp theo tên đầy đủ để thứ tự ổn định); trùng tên thì bỏ qua lần sau.
        /// </summary>
        /// <param name="_type"> Kiểu interface. </param>
        /// <returns> Mảng property, property của chính <paramref name="_type"/> đứng đầu. </returns>
        private static PropertyInfo[] GetInterfaceWritableProperties(Type _type)
        {
            var result = new List<PropertyInfo>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void AddFrom(Type t)
            {
                foreach (var prop in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (!IsWritableProperty(prop)) continue;
                    if (seen.Add(prop.Name))
                        result.Add(prop);
                }
            }

            AddFrom(_type);
            foreach (var iface in _type.GetInterfaces().OrderBy(i => i.FullName, StringComparer.Ordinal))
                AddFrom(iface);

            return result.ToArray();
        }

        /// <summary>
        /// Quyết định một property có được đưa vào INSERT / UPDATE / WHERE hay không.
        /// Bỏ qua <c>null</c>, <see cref="DBNull"/> và chuỗi rỗng.
        /// Nếu <paramref name="_declaredType"/> là interface, property thừa kế từ interface cha mà đang mang
        /// giá trị mặc định của kiểu không nullable (ví dụ <c>IsDelete = false</c>) cũng bị bỏ qua,
        /// vì giá trị đó gần như luôn có dù người dùng không gán.
        /// </summary>
        /// <param name="_value"> Giá trị hiện tại của property. </param>
        /// <param name="_prop"> Property đang xét. </param>
        /// <param name="_declaredType"> Kiểu <c>T</c> lúc gọi, không phải kiểu runtime của object. </param>
        /// <returns> <c>true</c> nếu giá trị được đưa vào câu lệnh; khi đó <paramref name="_value"/> không null. </returns>
        private static bool HasAssignedValue([NotNullWhen(true)] object? _value, PropertyInfo _prop, Type _declaredType)
        {
            if (IsNullOrEmpty(_value)) return false;

            // Chỉ áp dụng với interface: property của chính T vẫn theo quy tắc cũ (bool/int luôn được đưa vào).
            if (_declaredType.IsInterface
                && _prop.DeclaringType != null
                && _prop.DeclaringType != _declaredType
                && IsUnspecifiedValueTypeDefault(_value, _prop.PropertyType))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Kiểm tra giá trị có phải mặc định của kiểu giá trị không nullable hay không
        /// (<c>false</c>, <c>0</c>, <c>DateTime.MinValue</c>, <c>Guid.Empty</c>, enum = 0, ...).
        /// Kiểu nullable không áp dụng: <c>false</c> của <c>bool?</c> được coi là đã gán có chủ đích.
        /// </summary>
        /// <param name="_value"> Giá trị đã khác null. </param>
        /// <param name="_propertyType"> Kiểu của property. </param>
        /// <returns> <c>true</c> nếu đây là giá trị mặc định của kiểu không nullable. </returns>
        private static bool IsUnspecifiedValueTypeDefault(object _value, Type _propertyType)
        {
            if (!_propertyType.IsValueType || Nullable.GetUnderlyingType(_propertyType) != null)
                return false;

            object? defaultValue = Activator.CreateInstance(_propertyType);
            return Equals(_value, defaultValue);
        }

        /// <summary>
        /// Kiểm tra giá trị có coi là "trống" hay không: null, <see cref="DBNull"/> hoặc chuỗi rỗng.
        /// </summary>
        /// <param name="_value"> Giá trị cần kiểm tra. </param>
        /// <returns> <c>true</c> nếu giá trị trống; khi trả về <c>false</c> thì giá trị chắc chắn không null. </returns>
        private static bool IsNullOrEmpty([NotNullWhen(false)] object? _value)
        {
            if (_value == null || _value is DBNull) return true;
            if (_value is string s && s.Length == 0) return true;
            return false;
        }

        /// <summary>
        /// Đổi một giá trị .NET thành literal SQL Server, luôn dùng <see cref="CultureInfo.InvariantCulture"/>
        /// (không phụ thuộc cấu hình ngôn ngữ của máy):
        /// chuỗi/ký tự thành <c>N'...'</c>, bool thành 1/0, số giữ nguyên với dấu chấm thập phân,
        /// ngày giờ thành <c>'yyyy-MM-ddTHH:mm:ss.fff'</c>, Guid thành <c>'...'</c>, byte[] thành <c>0x...</c>, enum thành số.
        /// </summary>
        /// <param name="_value"> Giá trị khác null cần đổi. </param>
        /// <returns> Literal SQL tương ứng. </returns>
        /// <exception cref="ArgumentException"> Số thực là NaN hoặc vô cực (SQL Server không hỗ trợ). </exception>
        private static string FormatValue(object _value)
        {
            switch (_value)
            {
                case string s:
                    return $"N'{Escape(s)}'";

                case char c:
                    return $"N'{Escape(c.ToString())}'";

                case bool b:
                    return b ? "1" : "0";

                // Định dạng ISO 8601 có chữ T: không phụ thuộc SET DATEFORMAT / ngôn ngữ của SQL Server.
                // Giữ đến mili giây (kiểu datetime của SQL Server chỉ chính xác đến ~3ms).
                case DateTime dt:
                    return $"'{dt.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture)}'";

                case DateTimeOffset dto:
                    return $"'{dto.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture)}'";

                case DateOnly d:
                    return $"'{d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}'";

                case TimeOnly t:
                    return $"'{t.ToString("HH:mm:ss.fffffff", CultureInfo.InvariantCulture)}'";

                case TimeSpan ts:
                    return $"'{ts.ToString("c", CultureInfo.InvariantCulture)}'";

                case Guid g:
                    return $"'{g.ToString("D", CultureInfo.InvariantCulture)}'";

                case byte[] bytes:
                    return bytes.Length == 0 ? "0x" : "0x" + BitConverter.ToString(bytes).Replace("-", "");

                // "D" cho ra số của kiểu nền (int, long, ...) và không phụ thuộc culture
                case Enum e:
                    return e.ToString("D");

                case float f:
                    if (float.IsNaN(f) || float.IsInfinity(f))
                        throw new ArgumentException($"Giá trị float '{f}' không hợp lệ cho SQL Server.");
                    return f.ToString("R", CultureInfo.InvariantCulture);

                case double dbl:
                    if (double.IsNaN(dbl) || double.IsInfinity(dbl))
                        throw new ArgumentException($"Giá trị double '{dbl}' không hợp lệ cho SQL Server.");
                    return dbl.ToString("R", CultureInfo.InvariantCulture);

                // int, long, decimal, ... : định dạng theo InvariantCulture (dấu chấm thập phân, không phân cách hàng nghìn)
                case IFormattable formattable:
                    return formattable.ToString(null, CultureInfo.InvariantCulture);

                default:
                    return $"N'{Escape(_value.ToString() ?? string.Empty)}'";
            }
        }

        /// <summary>
        /// Escape dấu nháy đơn trong chuỗi bằng cách nhân đôi (<c>'</c> thành <c>''</c>).
        /// </summary>
        /// <param name="value"> Chuỗi cần escape. </param>
        /// <returns> Chuỗi đã escape; chuỗi rỗng nếu đầu vào null. </returns>
        private static string Escape(string value)
        {
            return value?.Replace("'", "''") ?? "";
        }

        /// <summary>
        /// Bọc tên cột trong <c>[ ]</c>. Mục là <c>*</c> hoặc đã bắt đầu bằng <c>[</c> thì giữ nguyên.
        /// </summary>
        /// <param name="_column"> Tên cột. </param>
        /// <returns> Tên cột đã bọc. </returns>
        private static string QuoteColumn(string _column)
        {
            var column = _column.Trim();
            return column == "*" || column.StartsWith('[') ? column : $"[{column}]";
        }

        /// <summary>
        /// Bọc tên bảng trong <c>[ ]</c>, hỗ trợ tên có schema: <c>dbo.DA</c> thành <c>[dbo].[DA]</c>.
        /// Tên đã chứa <c>[</c> được coi là người dùng tự bọc và giữ nguyên.
        /// </summary>
        /// <param name="_name"> Tên bảng. </param>
        /// <returns> Tên bảng đã bọc. </returns>
        /// <exception cref="ArgumentException"> Tên bảng trống. </exception>
        private static string QuoteTable(string _name)
        {
            if (string.IsNullOrWhiteSpace(_name))
                throw new ArgumentException("Tên bảng không được để trống.", nameof(_name));

            var name = _name.Trim();
            if (name.Contains('[')) return name;

            return string.Join(".", name.Split('.').Select(p => $"[{p.Trim().Replace("]", "]]")}]"));
        }
    }
}
