namespace FastDelete.Tests;

public class DeleteScriptStoreTests : IDisposable
{
    private readonly string _tempDir;

    public DeleteScriptStoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "fastdelete-tests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public async Task WriteScript_creates_file_and_ReadScript_returns_content()
    {
        var store = new DeleteScriptStore(_tempDir);
        var sql = "DELETE FROM [dbo].[Orders];";

        await store.WriteScriptAsync("MyTest", sql);
        var result = await store.ReadScriptAsync("MyTest");

        Assert.Equal(sql, result);
    }

    [Fact]
    public async Task WriteScript_creates_directory_if_missing()
    {
        var nested = Path.Combine(_tempDir, "sub", "dir");
        var store = new DeleteScriptStore(nested);

        await store.WriteScriptAsync("Test1", "DELETE FROM [dbo].[A];");

        Assert.True(File.Exists(Path.Combine(nested, "Test1.sql")));
    }

    [Fact]
    public async Task ReadScript_throws_when_file_does_not_exist()
    {
        var store = new DeleteScriptStore(_tempDir);

        var ex = await Assert.ThrowsAsync<FileNotFoundException>(
            () => store.ReadScriptAsync("NonExistent"));

        Assert.Contains("NonExistent", ex.Message);
    }

    [Fact]
    public void ScriptExists_returns_false_when_missing()
    {
        var store = new DeleteScriptStore(_tempDir);
        Assert.False(store.ScriptExists("Nope"));
    }

    [Fact]
    public async Task ScriptExists_returns_true_after_write()
    {
        var store = new DeleteScriptStore(_tempDir);
        await store.WriteScriptAsync("Exists", "sql");
        Assert.True(store.ScriptExists("Exists"));
    }

    [Fact]
    public async Task WriteScript_overwrites_existing_file()
    {
        var store = new DeleteScriptStore(_tempDir);
        await store.WriteScriptAsync("Overwrite", "old");
        await store.WriteScriptAsync("Overwrite", "new");

        var result = await store.ReadScriptAsync("Overwrite");
        Assert.Equal("new", result);
    }

    [Fact]
    public async Task RoundTrip_SqlGenerator_write_read_produces_identical_content()
    {
        var store = new DeleteScriptStore(_tempDir);
        var tables = new[]
        {
            new TableInfo("dbo", "OrderItems"),
            new TableInfo("dbo", "Orders"),
        };

        var script = SqlGenerator.GenerateDeleteScript(tables, "MyClass.MyMethod");

        await store.WriteScriptAsync("MyClass.MyMethod", script);
        var result = await store.ReadScriptAsync("MyClass.MyMethod");

        Assert.Equal(script, result);
        Assert.True(File.Exists(Path.Combine(_tempDir, "MyClass.MyMethod.sql")));
    }

    [Theory]
    [InlineData("Namespace.Class.Method", "Namespace.Class.Method")]
    [InlineData("Test<int>", "Test_int_")]
    [InlineData("a:b", "a_b")]
    public void SanitizeFileName_replaces_invalid_chars(string input, string expected)
    {
        Assert.Equal(expected, DeleteScriptStore.SanitizeFileName(input));
    }
}
