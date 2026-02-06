using System.Collections.Concurrent;
using Microsoft.Data.SqlClient;

namespace FastDelete;

public sealed class DatabaseCleaner(
    ITableDependencyResolver dependencyResolver,
    ITableChangeDetector changeDetector,
    IDeleteScriptStore scriptStore,
    ISqlExecutor sqlExecutor,
    DatabaseCleanerOptions options)
    : IDatabaseCleaner
{
    private readonly ConcurrentDictionary<string, IReadOnlySet<TableInfo>> _snapshots = new();

    public async Task BeforeTestAsync(SqlConnection connection, string testId)
    {
        if (options.Mode == CleanerMode.Learning)
        {
            var emptyTables = await changeDetector.SnapshotEmptyTablesAsync(connection);
            _snapshots[testId] = emptyTables;
        }
    }

    public async Task AfterTestAsync(SqlConnection connection, string testId)
    {
        string sql;

        if (options.Mode == CleanerMode.Learning)
        {
            sql = await BuildAndPersistScriptAsync(connection, testId);
        }
        else
        {
            sql = await scriptStore.ReadScriptAsync(testId);
        }

        if (!string.IsNullOrWhiteSpace(sql))
        {
            await sqlExecutor.ExecuteAsync(connection, sql);
        }
    }

    private async Task<string> BuildAndPersistScriptAsync(SqlConnection connection, string testId)
    {
        if (!_snapshots.TryRemove(testId, out var previouslyEmpty))
        {
            throw new InvalidOperationException(
                $"No snapshot found for test '{testId}'. Did you call BeforeTestAsync first?");
        }

        var modifiedTables = await changeDetector.GetModifiedTablesAsync(connection, previouslyEmpty);

        if (modifiedTables.Count == 0)
        {
            var emptyScript = SqlGenerator.GenerateDeleteScript([], testId);
            await scriptStore.WriteScriptAsync(testId, emptyScript);
            return emptyScript;
        }

        var allTablesInDeleteOrder = await dependencyResolver.GetDeleteOrderAsync(connection);
        var modifiedSet = new HashSet<TableInfo>(modifiedTables);
        var orderedDeletes = allTablesInDeleteOrder
            .Where(t => modifiedSet.Contains(t))
            .ToList();

        var sql = SqlGenerator.GenerateDeleteScript(orderedDeletes, testId);
        await scriptStore.WriteScriptAsync(testId, sql);
        return sql;
    }
}
