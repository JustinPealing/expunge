using Microsoft.Data.SqlClient;

namespace FastDelete;

public interface ITableDependencyResolver
{
    /// <summary>
    /// Queries the database for foreign key relationships and returns all user tables
    /// ordered so that child tables appear before the parent tables they reference.
    /// </summary>
    Task<IReadOnlyList<TableInfo>> GetDeleteOrderAsync(SqlConnection connection);
}
