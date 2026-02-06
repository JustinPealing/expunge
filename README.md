# FastDelete

Fast SQL Server integration test cleanup through pre-computed delete scripts.

Inspired by [Respawn](https://github.com/jbogard/Respawn), FastDelete takes a different approach: instead of dynamically figuring out what to clean on every test run, it has a **learning mode** that observes which tables each test modifies, generates the exact DELETE statements needed, and writes them to disk. Subsequent test runs execute those pre-generated scripts directly — no schema introspection, no dynamic SQL, just fast deletes.

## How it works

### Learning mode

1. **Before each test**: FastDelete snapshots which tables in the database are currently empty.
2. **Test runs**: Your test inserts data as usual.
3. **After each test**: FastDelete checks which previously-empty tables now contain rows, computes the correct deletion order (respecting foreign key constraints), and writes the DELETE statements to a `.sql` file alongside your test.

The generated scripts are deterministic and designed to be checked into source control — similar to snapshot testing.

### Execution mode

1. **Before each test**: No-op.
2. **Test runs**: Your test inserts data as usual.
3. **After each test**: FastDelete reads the pre-generated `.sql` script for the test and executes it. No schema queries, no detection overhead.

## Constraints

- **T-SQL (SQL Server) only** — uses `sys.tables`, `sys.foreign_keys`, and `EXISTS` queries.
- **Full table deletes** — targets tables that were empty at the start of a test and now contain rows. Doesn't handle partial cleanup of pre-existing data.

## Architecture

The library is composed of independently testable components:

| Component | Responsibility |
|---|---|
| `DependencyGraph` | Pure topological sort — computes FK-safe deletion order from a set of tables and foreign key edges. |
| `TableDependencyResolver` | Queries SQL Server metadata (`sys.foreign_keys`) and delegates to `DependencyGraph`. |
| `TableChangeDetector` | Snapshots empty tables using `EXISTS` queries; detects which previously-empty tables now have rows. |
| `DeleteScriptStore` | Reads and writes `.sql` files to disk, keyed by test ID. |
| `SqlGenerator` | Generates the T-SQL `DELETE FROM` statements from an ordered list of tables. |
| `DatabaseCleaner` | Orchestrator — ties the lifecycle together with `BeforeTestAsync` / `AfterTestAsync`. |

## Usage

```csharp
// Setup (once per test class / fixture)
var options = new DatabaseCleanerOptions
{
    Mode = CleanerMode.Learning,       // Switch to Execution once scripts are generated
    ScriptBasePath = "TestCleanupScripts"
};

var cleaner = new DatabaseCleaner(
    new TableDependencyResolver(),
    new TableChangeDetector(),
    new DeleteScriptStore(options.ScriptBasePath),
    new SqlExecutor(),
    options);

// In each test
await cleaner.BeforeTestAsync(connection, "MyNamespace.MyTestClass.MyTestMethod");

// ... run your test ...

await cleaner.AfterTestAsync(connection, "MyNamespace.MyTestClass.MyTestMethod");
```

## Building

```bash
dotnet build
```

## Testing

```bash
dotnet test
```

Unit tests cover the dependency graph, script store, SQL generation, and orchestration logic. No SQL Server instance required.

## Project structure

```
FastDelete.slnx
FastDelete/                # Library
FastDelete.Tests/          # Unit tests (xUnit)
.github/workflows/ci.yml  # Build + test
```

## License

MIT
