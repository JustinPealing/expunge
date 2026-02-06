namespace FastDelete;

public interface IDeleteScriptStore
{
    /// <summary>
    /// Writes the delete SQL script for a given test to disk.
    /// </summary>
    Task WriteScriptAsync(string testId, string sql);

    /// <summary>
    /// Reads the delete SQL script for a given test from disk.
    /// </summary>
    Task<string> ReadScriptAsync(string testId);

    /// <summary>
    /// Returns true if a delete script already exists for the given test.
    /// </summary>
    bool ScriptExists(string testId);
}
