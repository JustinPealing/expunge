using Microsoft.Data.SqlClient;

namespace FastDelete;

public sealed class SqlExecutor : ISqlExecutor
{
    public async Task ExecuteAsync(SqlConnection connection, string sql)
    {
        await using var cmd = new SqlCommand(sql, connection);
        await cmd.ExecuteNonQueryAsync();
    }
}
