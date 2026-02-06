using Microsoft.Data.SqlClient;

namespace FastDelete;

public sealed class TableChangeDetector : ITableChangeDetector
{
    public async Task<IReadOnlySet<TableInfo>> SnapshotEmptyTablesAsync(SqlConnection connection)
    {
        var allTables = await GetAllUserTablesAsync(connection);

        if (allTables.Count == 0)
            return new HashSet<TableInfo>();

        // Check each table for emptiness using NOT EXISTS — reliable even
        // within uncommitted transactions, unlike sys.dm_db_partition_stats.
        var unions = allTables.Select(t =>
            $"SELECT '{Escape(t.Schema)}' AS S, '{Escape(t.Name)}' AS N " +
            $"WHERE NOT EXISTS (SELECT 1 FROM {t.FullName})");

        var sql = string.Join("\nUNION ALL\n", unions);

        var empty = new HashSet<TableInfo>();
        await using var cmd = new SqlCommand(sql, connection);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            empty.Add(new TableInfo(reader.GetString(0), reader.GetString(1)));
        }

        return empty;
    }

    private static async Task<IReadOnlyList<TableInfo>> GetAllUserTablesAsync(SqlConnection connection)
    {
        const string sql = """
            SELECT s.name, t.name
            FROM sys.tables t
            INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
            WHERE t.is_ms_shipped = 0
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

    public async Task<IReadOnlyList<TableInfo>> GetModifiedTablesAsync(
        SqlConnection connection,
        IReadOnlySet<TableInfo> previouslyEmptyTables)
    {
        if (previouslyEmptyTables.Count == 0)
            return [];

        // Build a query that checks each previously-empty table for rows.
        // Uses UNION ALL with EXISTS for each table – one round-trip.
        var unions = previouslyEmptyTables.Select(t =>
            $"SELECT '{Escape(t.Schema)}' AS S, '{Escape(t.Name)}' AS N " +
            $"WHERE EXISTS (SELECT 1 FROM {t.FullName})");

        var sql = string.Join("\nUNION ALL\n", unions);

        var modified = new List<TableInfo>();
        await using var cmd = new SqlCommand(sql, connection);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            modified.Add(new TableInfo(reader.GetString(0), reader.GetString(1)));
        }

        return modified;
    }

    private static string Escape(string value) => value.Replace("'", "''");
}
