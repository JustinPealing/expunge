namespace FastDelete;

/// <summary>
/// Computes a safe deletion order for tables based on foreign key relationships.
/// Uses topological sort (Kahn's algorithm) so that child tables (the referencing side
/// of a foreign key) are deleted before parent tables they reference.
/// </summary>
public static class DependencyGraph
{
    /// <summary>
    /// Returns <paramref name="tables"/> ordered so that every table appears before
    /// any table it references via a foreign key.
    /// </summary>
    /// <param name="tables">All tables to include in the ordering.</param>
    /// <param name="foreignKeys">
    /// Foreign key relationships expressed as (child, parent) pairs where
    /// <c>child</c> has a FK column referencing <c>parent</c>.
    /// </param>
    public static IReadOnlyList<TableInfo> GetDeleteOrder(
        IReadOnlyList<TableInfo> tables,
        IReadOnlyList<(TableInfo Child, TableInfo Parent)> foreignKeys)
    {
        var tableSet = new HashSet<TableInfo>(tables);

        // adjacency: parent -> children that reference it
        var childrenOf = new Dictionary<TableInfo, List<TableInfo>>();
        // in-degree: how many parents does this table reference?
        var inDegree = new Dictionary<TableInfo, int>();

        foreach (var table in tableSet)
        {
            childrenOf[table] = [];
            inDegree[table] = 0;
        }

        foreach (var (child, parent) in foreignKeys)
        {
            // Only consider edges where both endpoints are in the table set.
            if (!tableSet.Contains(child) || !tableSet.Contains(parent))
                continue;

            // Self-referencing FKs don't affect delete order.
            if (child == parent)
                continue;

            childrenOf[parent].Add(child);
            inDegree[child]++;
        }

        // Kahn's algorithm – start with tables that reference nothing (in-degree 0).
        var queue = new Queue<TableInfo>();
        foreach (var table in tableSet)
        {
            if (inDegree[table] == 0)
                queue.Enqueue(table);
        }

        // We want children (referencing tables) first in the output, parents last.
        // Kahn's gives us parents first (nodes with no incoming edges first).
        // So we reverse at the end.
        var reverseOrder = new List<TableInfo>();

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            reverseOrder.Add(current);

            foreach (var child in childrenOf[current])
            {
                inDegree[child]--;
                if (inDegree[child] == 0)
                    queue.Enqueue(child);
            }
        }

        if (reverseOrder.Count != tableSet.Count)
        {
            // Cycle detected – include remaining tables at the end in arbitrary order.
            // A valid database schema shouldn't have FK cycles, but handle it gracefully.
            var visited = new HashSet<TableInfo>(reverseOrder);
            foreach (var table in tableSet)
            {
                if (!visited.Contains(table))
                    reverseOrder.Add(table);
            }
        }

        reverseOrder.Reverse();
        return reverseOrder;
    }
}
