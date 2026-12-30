namespace AgentsToolkit.Backend.Tests;

/// <summary>The scratch folders of tests that ran processes in them.</summary>
internal static class TestFolders
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    /// <summary>
    ///     Deletes the folder. Windows keeps a killed process's working folder for a moment after the process has ended, so
    ///     a refusal is tried again until the limit.
    /// </summary>
    public static async Task DeleteAsync(string folder)
    {
        var until = DateTime.UtcNow + Limit;
        while (true)
            try
            {
                Directory.Delete(folder, true);
                return;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException && DateTime.UtcNow < until)
            {
                await Task.Delay(100);
            }
    }
}
