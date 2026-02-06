using Microsoft.Data.SqlClient;

namespace FastDelete;

public interface ISqlExecutor
{
    Task ExecuteAsync(SqlConnection connection, string sql);
}
