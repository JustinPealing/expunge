namespace FastDelete.Tests;

public class SqlGeneratorTests
{
    [Fact]
    public void Empty_table_list_produces_comment_only()
    {
        var result = SqlGenerator.GenerateDeleteScript([], "MyTest");

        Assert.Contains("FastDelete v1", result);
        Assert.Contains("MyTest", result);
        Assert.DoesNotContain("DELETE FROM", result);
    }

    [Fact]
    public void Generates_delete_for_each_table_in_order()
    {
        var tables = new[]
        {
            new TableInfo("dbo", "OrderItems"),
            new TableInfo("dbo", "Orders"),
            new TableInfo("sales", "Customers")
        };

        var result = SqlGenerator.GenerateDeleteScript(tables, "OrderTest");

        var lines = result.Split(Environment.NewLine);
        var deleteLines = lines.Where(l => l.StartsWith("DELETE FROM")).ToArray();

        Assert.Equal(3, deleteLines.Length);
        Assert.Equal("DELETE FROM [dbo].[OrderItems];", deleteLines[0]);
        Assert.Equal("DELETE FROM [dbo].[Orders];", deleteLines[1]);
        Assert.Equal("DELETE FROM [sales].[Customers];", deleteLines[2]);
    }

    [Fact]
    public void Script_contains_header_with_test_id()
    {
        var tables = new[] { new TableInfo("dbo", "A") };
        var result = SqlGenerator.GenerateDeleteScript(tables, "Namespace.Class.Method");

        Assert.Contains("FastDelete v1", result);
        Assert.Contains("Namespace.Class.Method", result);
    }
}
