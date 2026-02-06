namespace FastDelete;

public enum CleanerMode
{
    /// <summary>
    /// Runs pre-generated delete scripts. Fails if no script exists for a test.
    /// </summary>
    Execution,

    /// <summary>
    /// Snapshots empty tables before each test, detects modifications after,
    /// and writes the required delete SQL to disk for future execution runs.
    /// </summary>
    Learning
}
