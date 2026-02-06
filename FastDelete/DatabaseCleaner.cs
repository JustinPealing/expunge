using System.Collections.Concurrent;
using Microsoft.Data.SqlClient;

namespace FastDelete;

public sealed class DatabaseCleaner : IDatabaseCleaner
{
    private readonly ITableDependencyResolver _dependencyResolver;
    private readonly ITableChangeDetector _changeDetector;
    private readonly IDeleteScriptStore _scriptStore;
    private readonly ISqlExecutor _sqlExecutor;
    private readonly DatabaseCleanerOptions _options;

    private readonly ConcurrentDictionary<string, IReadOnlySet<TableInfo>> _snapshots = new();

    public DatabaseCleaner(
        ITableDependencyResolver dependencyResolver,
        ITableChangeDetector changeDetector,
        IDeleteScriptStore scriptStore,
        ISqlExecutor sqlExecutor,
        DatabaseCleanerOptions options)
    {
        _dependencyResolver = dependencyResolver;
        _changeDetector = changeDetector;
        _scriptStore = scriptStore;
        _sqlExecutor = sqlExecutor;
        _options = options;
    }

    public async Task BeforeTestAsync(SqlConnection connection, string testId)
    {
        if (_options.Mode == CleanerMode.Learning)
        {
            var emptyTables = await _changeDetector.SnapshotEmptyTablesAsync(connection);
            _snapshots[testId] = emptyTables;
        }
    }

    public async Task AfterTestAsync(SqlConnection connection, string testId)
    {
        string sql;

        if (_options.Mode == CleanerMode.Learning)
        {
            sql = await BuildAndPersistScriptAsync(connection, testId);
        }
        else
        {
            sql = await _scriptStore.ReadScriptAsync(testId);
        }

        if (!string.IsNullOrWhiteSpace(sql))
        {
            await _sqlExecutor.ExecuteAsync(connection, sql);
        }
    }

    private async Task<string> BuildAndPersistScriptAsync(SqlConnection connection, string testId)
    {
        if (!_snapshots.TryRemove(testId, out var previouslyEmpty))
        {
            throw new InvalidOperationException(
                $"No snapshot found for test '{testId}'. Did you call BeforeTestAsync first?");
        }

        var modifiedTables = await _changeDetector.GetModifiedTablesAsync(connection, previouslyEmpty);

        if (modifiedTables.Count == 0)
        {
            var emptyScript = SqlGenerator.GenerateDeleteScript([], testId);
            await _scriptStore.WriteScriptAsync(testId, emptyScript);
            return emptyScript;
        }

        var allTablesInDeleteOrder = await _dependencyResolver.GetDeleteOrderAsync(connection);
        var modifiedSet = new HashSet<TableInfo>(modifiedTables);
        var orderedDeletes = allTablesInDeleteOrder
            .Where(t => modifiedSet.Contains(t))
            .ToList();

        var sql = SqlGenerator.GenerateDeleteScript(orderedDeletes, testId);
        await _scriptStore.WriteScriptAsync(testId, sql);
        return sql;
    }
}
