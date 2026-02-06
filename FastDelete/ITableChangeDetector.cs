using Microsoft.Data.SqlClient;

namespace FastDelete;

public interface ITableChangeDetector
{
    /// <summary>
    /// Returns the set of user tables that are currently empty.
    /// </summary>
    Task<IReadOnlySet<TableInfo>> SnapshotEmptyTablesAsync(SqlConnection connection);

    /// <summary>
    /// Given a set of tables that were previously empty, returns those that now contain rows.
    /// </summary>
    Task<IReadOnlyList<TableInfo>> GetModifiedTablesAsync(
        SqlConnection connection,
        IReadOnlySet<TableInfo> previouslyEmptyTables);
}
