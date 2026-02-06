namespace FastDelete;

/// <summary>
/// Generates T-SQL delete statements from a list of tables in the correct order.
/// </summary>
public static class SqlGenerator
{
    public static string GenerateDeleteScript(
        IReadOnlyList<TableInfo> tablesInDeleteOrder,
        string testId)
    {
        var lines = new List<string>
        {
            "-- FastDelete v1",
            $"-- Test: {testId}",
        };

        if (tablesInDeleteOrder.Count > 0)
        {
            lines.Add("");
            foreach (var table in tablesInDeleteOrder)
            {
                lines.Add($"DELETE FROM {table.FullName};");
            }
        }

        return string.Join(Environment.NewLine, lines);
    }
}
