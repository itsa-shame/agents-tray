using System.Text;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.Core.Services.Memory.Client;

/// <summary>
///     The routes of a server's folder copies (docs/shared-memory/PLAN.md, decision 9): the store's home marker
///     <c>~/.ai-memory.toml</c> of the service user, a <c>[routes.path."&lt;folder&gt;"]</c> table per copy, so the
///     store's hooks file a copy's sessions under the local folder's project. The file is the tray's, written whole;
///     one a person made there (without the tray's first line) is left as it is.
/// </summary>
public static class MemoryRoutesFile
{
    public const string Name = ".ai-memory.toml";

    /// <summary>The first line's beginning until 0.13.0.</summary>
    private const string OldHeader = "# Kept by Agents tray:";

    /// <summary>The first line of a file the tray wrote.</summary>
    public const string Header = "# Kept by Agents Toolkit: the shared memory's projects of the folder copies. Changes are overwritten.";

    /// <summary>The store's default workspace, where this computer's projects are.</summary>
    private const string Workspace = "default";

    /// <summary>The marker's text for the routes, by folder; empty for none.</summary>
    public static string Text(IEnumerable<MemoryRoute> routes)
    {
        var text = new StringBuilder();
        foreach (var route in routes.DistinctBy(route => route.Folder).OrderBy(route => route.Folder, StringComparer.Ordinal))
        {
            text.Append('\n').Append("[routes.path.").Append(Quoted(route.Folder)).Append("]\n");
            text.Append("route_workspace = ").Append(Quoted(Workspace)).Append('\n');
            text.Append("route_project = ").Append(Quoted(route.Project)).Append('\n');
        }

        return text.Length == 0 ? "" : Header + "\n" + text;
    }

    /// <summary>
    ///     The marker in <paramref name="home" /> brought to the routes: written, or removed when there are none.
    /// </summary>
    /// <returns>False when the file there is not the tray's: nothing was changed.</returns>
    /// <exception cref="IOException">The file cannot be read or written.</exception>
    public static bool Apply(string home, IReadOnlyCollection<MemoryRoute> routes)
    {
        var file = Path.Combine(home, Name);
        var existing = File.Exists(file) ? File.ReadAllText(file) : null;
        if (existing is not null && !existing.StartsWith(Header, StringComparison.Ordinal) &&
            !existing.StartsWith(OldHeader, StringComparison.Ordinal)) return false;

        var wanted = Text(routes);
        if (wanted.Length == 0)
        {
            if (existing is not null) File.Delete(file);
        }
        else if (wanted != existing)
        {
            SharedFile.WriteAllTextAtomic(file, wanted);
        }

        return true;
    }

    /// <summary>A TOML basic string.</summary>
    private static string Quoted(string value)
    {
        return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }
}
