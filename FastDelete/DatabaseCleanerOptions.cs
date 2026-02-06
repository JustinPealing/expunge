namespace FastDelete;

public sealed class DatabaseCleanerOptions
{
    /// <summary>
    /// Whether to run in learning mode (snapshot + write scripts) or
    /// execution mode (read + run pre-generated scripts).
    /// </summary>
    public CleanerMode Mode { get; set; } = CleanerMode.Execution;

    /// <summary>
    /// Base directory where delete scripts are stored.
    /// Relative paths are resolved against the current working directory.
    /// </summary>
    public string ScriptBasePath { get; set; } = ".fastdelete";
}
