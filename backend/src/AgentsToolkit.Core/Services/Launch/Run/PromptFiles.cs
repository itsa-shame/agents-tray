using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Paths;

namespace AgentsToolkit.Core.Services.Launch.Run;

/// <summary>
///     Prompts too long for an agent's input, a file each, which the input names instead. They stay for
///     <see cref="Lifetime" />: the user may send the input days later.
/// </summary>
public sealed class PromptFiles(AppPaths paths)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    /// <summary>The prompt's file; older ones are swept on the way.</summary>
    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder is not writable.</exception>
    public string Write(string id, string prompt, DateTimeOffset now)
    {
        Directory.CreateDirectory(paths.PromptsDir);
        foreach (var stale in Directory.GetFiles(paths.PromptsDir, "*.md")
                     .Where(file => now - File.GetLastWriteTimeUtc(file) > Lifetime))
            SharedFile.TryDelete(stale);
        var path = Path.Combine(paths.PromptsDir, id + ".md");
        SharedFile.WriteAllTextAtomic(path, prompt);
        return path;
    }

    public void Delete(string path)
    {
        SharedFile.TryDelete(path);
    }
}
