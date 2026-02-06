using Microsoft.Data.SqlClient;

namespace FastDelete;

public interface IDatabaseCleaner
{
    /// <summary>
    /// Called before a test runs. In learning mode this snapshots the empty tables.
    /// </summary>
    Task BeforeTestAsync(SqlConnection connection, string testId);

    /// <summary>
    /// Called after a test runs. Detects changes or reads the pre-generated script,
    /// executes the cleanup SQL, and (in learning mode) persists the script to disk.
    /// </summary>
    Task AfterTestAsync(SqlConnection connection, string testId);
}
