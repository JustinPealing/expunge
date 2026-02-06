namespace FastDelete;

public sealed class DeleteScriptStore : IDeleteScriptStore
{
    private readonly string _basePath;

    public DeleteScriptStore(string basePath)
    {
        _basePath = basePath;
    }

    public async Task WriteScriptAsync(string testId, string sql)
    {
        var path = GetPath(testId);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, sql);
    }

    public async Task<string> ReadScriptAsync(string testId)
    {
        var path = GetPath(testId);
        if (!File.Exists(path))
            throw new FileNotFoundException(
                $"No delete script found for test '{testId}'. " +
                "Run in Learning mode first to generate it.",
                path);

        return await File.ReadAllTextAsync(path);
    }

    public bool ScriptExists(string testId)
    {
        return File.Exists(GetPath(testId));
    }

    private string GetPath(string testId)
    {
        var sanitized = SanitizeFileName(testId);
        return Path.Combine(_basePath, sanitized + ".sql");
    }

    internal static string SanitizeFileName(string testId)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = testId.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (Array.IndexOf(invalid, chars[i]) >= 0)
                chars[i] = '_';
        }

        return new string(chars);
    }
}
