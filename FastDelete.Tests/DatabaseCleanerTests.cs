using NSubstitute;

namespace FastDelete.Tests;

public class DatabaseCleanerTests
{
    private readonly ITableDependencyResolver _dependencyResolver = Substitute.For<ITableDependencyResolver>();
    private readonly ITableChangeDetector _changeDetector = Substitute.For<ITableChangeDetector>();
    private readonly IDeleteScriptStore _scriptStore = Substitute.For<IDeleteScriptStore>();
    private readonly ISqlExecutor _sqlExecutor = Substitute.For<ISqlExecutor>();

    private DatabaseCleaner CreateCleaner(CleanerMode mode) =>
        new(_dependencyResolver, _changeDetector, _scriptStore, _sqlExecutor,
            new DatabaseCleanerOptions { Mode = mode });

    private static TableInfo T(string name) => new("dbo", name);

    // --- Learning mode ---

    [Fact]
    public async Task Learning_BeforeTest_snapshots_empty_tables()
    {
        var cleaner = CreateCleaner(CleanerMode.Learning);
        var emptyTables = new HashSet<TableInfo> { T("A"), T("B") } as IReadOnlySet<TableInfo>;
        _changeDetector.SnapshotEmptyTablesAsync(Arg.Any<Microsoft.Data.SqlClient.SqlConnection>()!)
            .Returns(emptyTables);

        await cleaner.BeforeTestAsync(null!, "test1");

        await _changeDetector.Received(1)
            .SnapshotEmptyTablesAsync(Arg.Any<Microsoft.Data.SqlClient.SqlConnection>()!);
    }

    [Fact]
    public async Task Learning_AfterTest_detects_changes_and_writes_script()
    {
        var cleaner = CreateCleaner(CleanerMode.Learning);
        var emptyTables = new HashSet<TableInfo> { T("Orders"), T("OrderItems") } as IReadOnlySet<TableInfo>;

        _changeDetector.SnapshotEmptyTablesAsync(Arg.Any<Microsoft.Data.SqlClient.SqlConnection>()!)
            .Returns(emptyTables);
        _changeDetector.GetModifiedTablesAsync(
                Arg.Any<Microsoft.Data.SqlClient.SqlConnection>()!, emptyTables)
            .Returns(new List<TableInfo> { T("Orders"), T("OrderItems") });
        _dependencyResolver.GetDeleteOrderAsync(Arg.Any<Microsoft.Data.SqlClient.SqlConnection>()!)
            .Returns(new List<TableInfo> { T("OrderItems"), T("Orders") });

        await cleaner.BeforeTestAsync(null!, "test1");
        await cleaner.AfterTestAsync(null!, "test1");

        await _scriptStore.Received(1).WriteScriptAsync("test1", Arg.Is<string>(s =>
            s.Contains("DELETE FROM [dbo].[OrderItems]") &&
            s.Contains("DELETE FROM [dbo].[Orders]")));

        await _sqlExecutor.Received(1).ExecuteAsync(
            Arg.Any<Microsoft.Data.SqlClient.SqlConnection>()!,
            Arg.Is<string>(s => s.Contains("DELETE FROM")));
    }

    [Fact]
    public async Task Learning_AfterTest_without_BeforeTest_throws()
    {
        var cleaner = CreateCleaner(CleanerMode.Learning);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => cleaner.AfterTestAsync(null!, "missing"));
    }

    [Fact]
    public async Task Learning_AfterTest_with_no_changes_writes_comment_only_script()
    {
        var cleaner = CreateCleaner(CleanerMode.Learning);
        var emptyTables = new HashSet<TableInfo> { T("A") } as IReadOnlySet<TableInfo>;

        _changeDetector.SnapshotEmptyTablesAsync(Arg.Any<Microsoft.Data.SqlClient.SqlConnection>()!)
            .Returns(emptyTables);
        _changeDetector.GetModifiedTablesAsync(
                Arg.Any<Microsoft.Data.SqlClient.SqlConnection>()!, emptyTables)
            .Returns(new List<TableInfo>());

        await cleaner.BeforeTestAsync(null!, "test-empty");
        await cleaner.AfterTestAsync(null!, "test-empty");

        await _scriptStore.Received(1).WriteScriptAsync("test-empty", Arg.Is<string>(s =>
            s.Contains("FastDelete v1") && !s.Contains("DELETE FROM")));
    }

    // --- Execution mode ---

    [Fact]
    public async Task Execution_BeforeTest_does_not_snapshot()
    {
        var cleaner = CreateCleaner(CleanerMode.Execution);

        await cleaner.BeforeTestAsync(null!, "test1");

        await _changeDetector.DidNotReceive()
            .SnapshotEmptyTablesAsync(Arg.Any<Microsoft.Data.SqlClient.SqlConnection>()!);
    }

    [Fact]
    public async Task Execution_AfterTest_reads_and_executes_script()
    {
        var cleaner = CreateCleaner(CleanerMode.Execution);
        var script = "DELETE FROM [dbo].[Orders];";
        _scriptStore.ReadScriptAsync("test1").Returns(script);

        await cleaner.AfterTestAsync(null!, "test1");

        await _scriptStore.Received(1).ReadScriptAsync("test1");
        await _sqlExecutor.Received(1).ExecuteAsync(
            Arg.Any<Microsoft.Data.SqlClient.SqlConnection>()!, script);
    }
}
