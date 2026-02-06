using System.Runtime.CompilerServices;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace FastDelete.Examples;

public class DatabaseFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder().Build();

    public string ConnectionString => _container.GetConnectionString();

    public string ScriptBasePath { get; } = Path.Combine(GetProjectDir(), "_fastdelete");

    public DatabaseCleaner Cleaner { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using var conn = new SqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("""
            CREATE TABLE [dbo].[Customers] (
                Id INT IDENTITY PRIMARY KEY,
                Name NVARCHAR(100) NOT NULL
            );
            CREATE TABLE [dbo].[Orders] (
                Id INT IDENTITY PRIMARY KEY,
                CustomerId INT NOT NULL REFERENCES [dbo].[Customers](Id),
                Total DECIMAL(10,2) NOT NULL
            );
            CREATE TABLE [dbo].[OrderItems] (
                Id INT IDENTITY PRIMARY KEY,
                OrderId INT NOT NULL REFERENCES [dbo].[Orders](Id),
                Product NVARCHAR(100) NOT NULL,
                Quantity INT NOT NULL
            );
            """, conn);
        await cmd.ExecuteNonQueryAsync();

        Cleaner = new DatabaseCleaner(
            new TableDependencyResolver(),
            new TableChangeDetector(),
            new DeleteScriptStore(ScriptBasePath),
            new SqlExecutor(),
            new DatabaseCleanerOptions { Mode = CleanerMode.Learning });
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    private static string GetProjectDir([CallerFilePath] string callerPath = "")
        => Path.GetDirectoryName(callerPath)!;
}
