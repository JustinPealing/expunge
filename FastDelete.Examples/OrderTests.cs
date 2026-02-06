using Microsoft.Data.SqlClient;

namespace FastDelete.Examples;

public class OrderTests(DatabaseFixture db) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task Insert_order_is_cleaned_up()
    {
        var testId = "OrderTests.Insert_order_is_cleaned_up";
        await using var conn = new SqlConnection(db.ConnectionString);
        await conn.OpenAsync();

        await db.Cleaner.BeforeTestAsync(conn, testId);

        // Insert test data
        var customerId = await InsertAsync(conn,
            "INSERT INTO [dbo].[Customers] (Name) OUTPUT INSERTED.Id VALUES ('Alice')");
        await ExecuteAsync(conn,
            $"INSERT INTO [dbo].[Orders] (CustomerId, Total) VALUES ({customerId}, 99.99)");

        // Verify data was written
        Assert.Equal(1, await CountAsync(conn, "Customers"));
        Assert.Equal(1, await CountAsync(conn, "Orders"));

        // FastDelete detects changes, writes script, and cleans up
        await db.Cleaner.AfterTestAsync(conn, testId);

        // Tables are clean
        Assert.Equal(0, await CountAsync(conn, "Orders"));
        Assert.Equal(0, await CountAsync(conn, "Customers"));

        // Script file was written to _fastdelete/
        var scriptPath = Path.Combine(db.ScriptBasePath, $"{testId}.sql");
        Assert.True(File.Exists(scriptPath), $"Expected script at {scriptPath}");
        var script = await File.ReadAllTextAsync(scriptPath);
        Assert.Contains("DELETE FROM [dbo].[Orders]", script);
        Assert.Contains("DELETE FROM [dbo].[Customers]", script);
    }

    [Fact]
    public async Task Insert_order_with_items_is_cleaned_up()
    {
        var testId = "OrderTests.Insert_order_with_items_is_cleaned_up";
        await using var conn = new SqlConnection(db.ConnectionString);
        await conn.OpenAsync();

        await db.Cleaner.BeforeTestAsync(conn, testId);

        // Insert a full order with line items
        var customerId = await InsertAsync(conn,
            "INSERT INTO [dbo].[Customers] (Name) OUTPUT INSERTED.Id VALUES ('Bob')");
        var orderId = await InsertAsync(conn,
            $"INSERT INTO [dbo].[Orders] (CustomerId, Total) OUTPUT INSERTED.Id VALUES ({customerId}, 250.00)");
        await ExecuteAsync(conn,
            $"INSERT INTO [dbo].[OrderItems] (OrderId, Product, Quantity) VALUES ({orderId}, 'Widget', 5)");
        await ExecuteAsync(conn,
            $"INSERT INTO [dbo].[OrderItems] (OrderId, Product, Quantity) VALUES ({orderId}, 'Gadget', 2)");

        Assert.Equal(1, await CountAsync(conn, "Customers"));
        Assert.Equal(1, await CountAsync(conn, "Orders"));
        Assert.Equal(2, await CountAsync(conn, "OrderItems"));

        await db.Cleaner.AfterTestAsync(conn, testId);

        Assert.Equal(0, await CountAsync(conn, "OrderItems"));
        Assert.Equal(0, await CountAsync(conn, "Orders"));
        Assert.Equal(0, await CountAsync(conn, "Customers"));

        // Script deletes in FK-safe order: children before parents
        var script = await File.ReadAllTextAsync(
            Path.Combine(db.ScriptBasePath, $"{testId}.sql"));
        var deleteLines = script.Split(Environment.NewLine)
            .Where(l => l.StartsWith("DELETE FROM"))
            .ToList();
        Assert.Equal(3, deleteLines.Count);
        Assert.Contains("[dbo].[OrderItems]", deleteLines[0]);
    }

    private static async Task<int> InsertAsync(SqlConnection conn, string sql)
    {
        await using var cmd = new SqlCommand(sql, conn);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    private static async Task ExecuteAsync(SqlConnection conn, string sql)
    {
        await using var cmd = new SqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<int> CountAsync(SqlConnection conn, string table)
    {
        await using var cmd = new SqlCommand($"SELECT COUNT(*) FROM [dbo].[{table}]", conn);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }
}
