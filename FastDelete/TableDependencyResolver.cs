using Microsoft.Data.SqlClient;

namespace FastDelete;

public sealed class TableDependencyResolver : ITableDependencyResolver
{
    public async Task<IReadOnlyList<TableInfo>> GetDeleteOrderAsync(SqlConnection connection)
    {
        var tables = await GetAllTablesAsync(connection);
        var foreignKeys = await GetForeignKeysAsync(connection);
        return DependencyGraph.GetDeleteOrder(tables, foreignKeys);
    }

    private static async Task<IReadOnlyList<TableInfo>> GetAllTablesAsync(SqlConnection connection)
    {
        const string sql = """
            SELECT s.name AS SchemaName, t.name AS TableName
            FROM sys.tables t
            INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
            WHERE t.is_ms_shipped = 0
            ORDER BY s.name, t.name
            """;

        var tables = new List<TableInfo>();
        await using var cmd = new SqlCommand(sql, connection);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            tables.Add(new TableInfo(reader.GetString(0), reader.GetString(1)));
        }

        return tables;
    }

    private static async Task<IReadOnlyList<(TableInfo Child, TableInfo Parent)>> GetForeignKeysAsync(
        SqlConnection connection)
    {
        const string sql = """
            SELECT
                OBJECT_SCHEMA_NAME(fk.parent_object_id) AS ChildSchema,
                OBJECT_NAME(fk.parent_object_id)         AS ChildTable,
                OBJECT_SCHEMA_NAME(fk.referenced_object_id) AS ParentSchema,
                OBJECT_NAME(fk.referenced_object_id)         AS ParentTable
            FROM sys.foreign_keys fk
            """;

        var keys = new List<(TableInfo, TableInfo)>();
        await using var cmd = new SqlCommand(sql, connection);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var child = new TableInfo(reader.GetString(0), reader.GetString(1));
            var parent = new TableInfo(reader.GetString(2), reader.GetString(3));
            keys.Add((child, parent));
        }

        return keys;
    }
}
