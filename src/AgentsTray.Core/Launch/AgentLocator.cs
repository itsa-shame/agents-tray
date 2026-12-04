using AgentsTray.Core.Platform;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Launch;

/// <summary>The folders an executable is looked for in, besides PATH.</summary>
public sealed record LocatorFolders(string Home, string? LocalAppData, string? AppData)
{
    public static LocatorFolders Default()
    {
        return new LocatorFolders(
            Host.HomeDirectory(),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
    }
}

/// <summary>
///     Finds an agent's executable: its installer's own place first, then other well-known places, then
///     PATH. On Windows a native .exe wins over an npm .cmd shim of the same name.
/// </summary>
public static class AgentLocator
{
    public static string? Find(AgentKind kind, HostOs os, LocatorFolders folders, string? pathVariable)
    {
        return kind switch
        {
            AgentKind.Claude => ClaudeLocator.Find(os, folders.Home, pathVariable),
            _ => Candidates(kind, os, folders, pathVariable).FirstOrDefault(File.Exists)
        };
    }

    public static string? FindDefault(AgentKind kind)
    {
        return Find(kind, Host.Current, LocatorFolders.Default(), Environment.GetEnvironmentVariable("PATH"));
    }

    /// <summary>The command name, as the user would type it.</summary>
    public static string CommandName(AgentKind kind)
    {
        return kind switch
        {
            AgentKind.Codex => "codex",
            AgentKind.Antigravity => "agy",
            _ => "claude"
        };
    }

    internal static IEnumerable<string> Candidates(AgentKind kind, HostOs os, LocatorFolders folders,
        string? pathVariable)
    {
        var name = CommandName(kind);
        var names = os == HostOs.Windows ? new[] { name + ".exe", name + ".cmd" } : [name];
        var pathEntries = (pathVariable ?? "").Split(Host.PathListSeparator(os))
            .Select(entry => entry.Trim().Trim('"'))
            .Where(IsUsable)
            .ToList();
        var exact = WellKnown(kind, os, folders);
        var searched = pathEntries.Concat(SearchFolders(kind, os, folders));
        return exact.Concat(searched.SelectMany(folder => names.Select(file => Path.Combine(folder, file))));
    }

    /// <summary>Files the official installers write.</summary>
    private static IEnumerable<string> WellKnown(AgentKind kind, HostOs os, LocatorFolders folders)
    {
        if (os == HostOs.Windows)
        {
            if (folders.LocalAppData is { Length: > 0 } local)
            {
                yield return kind == AgentKind.Codex
                    ? Path.Combine(local, "Programs", "OpenAI", "Codex", "bin", "codex.exe")
                    : Path.Combine(local, "agy", "bin", "agy.exe");
                if (kind == AgentKind.Antigravity)
                    yield return Path.Combine(local, "Microsoft", "WinGet", "Links", "agy.exe");
            }

            yield break;
        }

        yield return Path.Combine(folders.Home, ".local", "bin", CommandName(kind));
    }

    /// <summary>Folders searched after PATH: a GUI app on macOS gets a minimal PATH.</summary>
    private static IEnumerable<string> SearchFolders(AgentKind kind, HostOs os, LocatorFolders folders)
    {
        if (os == HostOs.Windows)
        {
            if (kind == AgentKind.Codex && folders.AppData is { Length: > 0 } roaming)
                yield return Path.Combine(roaming, "npm");

            yield break;
        }

        yield return "/opt/homebrew/bin";
        yield return "/usr/local/bin";
        yield return "/usr/bin";
        if (kind == AgentKind.Codex)
        {
            yield return Path.Combine(folders.Home, ".npm-global", "bin");
            yield return Path.Combine(folders.Home, ".bun", "bin");
        }
    }

    private static bool IsUsable(string directory)
    {
        try
        {
            return directory.Length > 0 && Path.IsPathFullyQualified(directory);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}