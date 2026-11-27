namespace Contellation.General.Interfaces.Server
{
    public interface In_QuerySQLServer
    {
        /// <summary>
        /// Builds a SQL SELECT statement from the specified table, columns, and filter entity.
        /// </summary>
        /// <typeparam name="T">The entity type used to define filter values.</typeparam>
        /// <param name="_whereEntity">The optional entity whose populated properties define the WHERE conditions.</param>
        /// <param name="_tableName">The optional name of the table to query.</param>
        /// <param name="_columns">The optional columns to include in the SELECT statement.</param>
        /// <returns>The generated SQL SELECT statement.</returns>
        string BuildSelect<T>(
            T? _whereEntity = default,
            string? _tableName = "",
            IEnumerable<string>? _columns = null
        );

        /// <summary>
        /// Builds a SQL INSERT statement for an entity.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="_entity">The entity whose values are used to build the SQL INSERT statement.</param>
        /// <param name="_tableName">The table name for the INSERT statement.</param>
        /// <returns>The SQL INSERT statement.</returns>
        public string BuildInsert<T>(
            T _entity,
            string? _tableName = ""
        );

        /// <summary>
        /// Builds a SQL update statement from an entity.
        /// </summary>
        /// <typeparam name="T">The entity type used to build the update statement.</typeparam>
        /// <param name="_entity">The entity containing the values to update.</param>
        /// <param name="_primaryKey">The primary key column name. An empty value uses the default primary key.</param>
        /// <param name="_tableName">The table name. An empty value uses the entity name.</param>
        /// <returns>The generated SQL update statement.</returns>
        public string BuildUpdate<T>(
            T _entity,
            string _primaryKey = "",
            string _tableName = ""
        );

        /// <summary>
        /// Builds a SQL update statement for the specified entity.
        /// </summary>
        /// <typeparam name="T">The entity and where-clause value type.</typeparam>
        /// <param name="_entity">The entity containing the values to update.</param>
        /// <param name="_whereEntity">The entity containing the values used to identify the rows.</param>
        /// <param name="_tableName">The target table name. The table name is derived from the entity type when not specified.</param>
        /// <returns>The generated SQL update statement.</returns>
        public string BuildUpdate<T>(
            T _entity,
            T _whereEntity,
            string _tableName = ""
        );

        /// <summary>
        /// Builds a DELETE SQL statement for the specified entity.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="_entity">The entity used to build the DELETE statement.</param>
        /// <param name="_primaryKey">The primary key column name.</param>
        /// <param name="_tableName">The table name.</param>
        /// <returns>A DELETE SQL statement.</returns>
        public string BuildDelete<T>(
            T _entity,
            string? _primaryKey = "",
            string? _tableName = ""
        );

        /// <summary>
        /// Builds a SQL DELETE statement from the specified condition entity and table name.
        /// </summary>
        /// <typeparam name="T">The type of the entity that defines the WHERE conditions.</typeparam>
        /// <param name="_whereEntity">The entity containing values used to build the DELETE condition.</param>
        /// <param name="_tableName">The name of the table to delete from. If omitted or empty, the table name is derived from the entity type.</param>
        /// <returns>The generated SQL DELETE statement.</returns>
        public string BuildDeleteByCondition<T>(
            T _whereEntity,
            string? _tableName = ""
        );

        public string BuildExecute(
            string spName,
            object? parameters = null
        );
    }
}
