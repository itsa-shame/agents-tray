using System.Collections.Concurrent;

namespace AgentsToolkit.Core.Services.ServerSetup.Steps;

/// <summary>
///     The server-side scripts (<c>Services/ServerSetup/Scripts/*.sh</c>, embedded in Core): POSIX sh, LF line ends
///     whatever the checkout did, read once.
/// </summary>
public static class ScriptSource
{
    private const string Prefix = "AgentsToolkit.ServerSetup.";

    private static readonly ConcurrentDictionary<string, string> Loaded = new(StringComparer.Ordinal);

    /// <summary>The script <paramref name="name" />.sh.</summary>
    /// <exception cref="InvalidOperationException">No such script is embedded (a build defect).</exception>
    public static string Text(string name)
    {
        return Loaded.GetOrAdd(name, static key =>
        {
            using var stream = typeof(ScriptSource).Assembly.GetManifestResourceStream(Prefix + key + ".sh") ??
                               throw new InvalidOperationException($"The script {key}.sh is not embedded.");
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd().ReplaceLineEndings("\n");
        });
    }
}
