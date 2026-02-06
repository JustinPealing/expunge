namespace FastDelete.Tests;

public class DependencyGraphTests
{
    private static TableInfo T(string name) => new("dbo", name);

    [Fact]
    public void No_tables_returns_empty()
    {
        var result = DependencyGraph.GetDeleteOrder([], []);
        Assert.Empty(result);
    }

    [Fact]
    public void Single_table_no_fks_returns_that_table()
    {
        var tables = new[] { T("Orders") };
        var result = DependencyGraph.GetDeleteOrder(tables, []);
        Assert.Single(result);
        Assert.Equal(T("Orders"), result[0]);
    }

    [Fact]
    public void Child_table_appears_before_parent()
    {
        // OrderItems references Orders
        var tables = new[] { T("Orders"), T("OrderItems") };
        var fks = new[] { (Child: T("OrderItems"), Parent: T("Orders")) };

        var result = DependencyGraph.GetDeleteOrder(tables, fks);

        var orderItemsIndex = IndexOf(result, T("OrderItems"));
        var ordersIndex = IndexOf(result, T("Orders"));

        Assert.True(orderItemsIndex < ordersIndex,
            "OrderItems should be deleted before Orders");
    }

    [Fact]
    public void Three_level_chain_is_ordered_correctly()
    {
        // LineItems -> OrderItems -> Orders
        var tables = new[] { T("Orders"), T("OrderItems"), T("LineItems") };
        var fks = new[]
        {
            (Child: T("OrderItems"), Parent: T("Orders")),
            (Child: T("LineItems"), Parent: T("OrderItems"))
        };

        var result = DependencyGraph.GetDeleteOrder(tables, fks);

        var lineItemsIdx = IndexOf(result, T("LineItems"));
        var orderItemsIdx = IndexOf(result, T("OrderItems"));
        var ordersIdx = IndexOf(result, T("Orders"));

        Assert.True(lineItemsIdx < orderItemsIdx, "LineItems before OrderItems");
        Assert.True(orderItemsIdx < ordersIdx, "OrderItems before Orders");
    }

    [Fact]
    public void Diamond_dependency_is_handled()
    {
        //   A
        //  / \
        // B   C
        //  \ /
        //   D
        // B->A, C->A, D->B, D->C
        var tables = new[] { T("A"), T("B"), T("C"), T("D") };
        var fks = new[]
        {
            (Child: T("B"), Parent: T("A")),
            (Child: T("C"), Parent: T("A")),
            (Child: T("D"), Parent: T("B")),
            (Child: T("D"), Parent: T("C"))
        };

        var result = DependencyGraph.GetDeleteOrder(tables, fks);

        Assert.True(IndexOf(result, T("D")) < IndexOf(result, T("B")));
        Assert.True(IndexOf(result, T("D")) < IndexOf(result, T("C")));
        Assert.True(IndexOf(result, T("B")) < IndexOf(result, T("A")));
        Assert.True(IndexOf(result, T("C")) < IndexOf(result, T("A")));
    }

    [Fact]
    public void Self_referencing_fk_is_ignored()
    {
        // Employees references itself (manager FK)
        var tables = new[] { T("Employees") };
        var fks = new[] { (Child: T("Employees"), Parent: T("Employees")) };

        var result = DependencyGraph.GetDeleteOrder(tables, fks);
        Assert.Single(result);
        Assert.Equal(T("Employees"), result[0]);
    }

    [Fact]
    public void Fks_referencing_tables_outside_set_are_ignored()
    {
        // OrderItems -> Orders, but Orders is not in the table set
        var tables = new[] { T("OrderItems") };
        var fks = new[] { (Child: T("OrderItems"), Parent: T("Orders")) };

        var result = DependencyGraph.GetDeleteOrder(tables, fks);
        Assert.Single(result);
        Assert.Equal(T("OrderItems"), result[0]);
    }

    [Fact]
    public void Unrelated_tables_are_all_included()
    {
        var tables = new[] { T("A"), T("B"), T("C") };
        var result = DependencyGraph.GetDeleteOrder(tables, []);

        Assert.Equal(3, result.Count);
        Assert.Contains(T("A"), result);
        Assert.Contains(T("B"), result);
        Assert.Contains(T("C"), result);
    }

    [Fact]
    public void Cycle_still_includes_all_tables()
    {
        // A -> B -> A (shouldn't happen in a real DB, but handle gracefully)
        var tables = new[] { T("A"), T("B") };
        var fks = new[]
        {
            (Child: T("A"), Parent: T("B")),
            (Child: T("B"), Parent: T("A"))
        };

        var result = DependencyGraph.GetDeleteOrder(tables, fks);
        Assert.Equal(2, result.Count);
        Assert.Contains(T("A"), result);
        Assert.Contains(T("B"), result);
    }

    private static int IndexOf(IReadOnlyList<TableInfo> list, TableInfo item)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i] == item) return i;
        }

        return -1;
    }
}
