using AgentsToolkit.Core.Platform;
using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Core.Services.FolderSync.Git;

/// <summary>
///     What git ignores in a repository's folder: its rules as Mutagen's patterns (<see cref="GitIgnoreRules" />), read from
///     the files git reads (the user's excludes file, <c>info/exclude</c>, every <c>.gitignore</c> git does not ignore), then
///     the exceptions for the files it tracks although a rule matches them (<see cref="GitTrackedExceptions" />), and the
///     paths it ignores now (the review shows them).
/// </summary>
/// <param name="home">The user's home, where git's default excludes file is (<c>~/.config/git/ignore</c>); null: this user's.</param>
public sealed class GitIgnores(string folder, GitRunner git, string? home = null)
{
    /// <summary>The rules, in git's order, then the tracked files' exceptions; files that cannot be read are left out.</summary>
    public IReadOnlyList<string> Rules()
    {
        var patterns = new List<string>();
        foreach (var file in new[] { ExcludesFile(), InfoExclude() })
            if (file is not null && Read(file) is { } text)
                patterns.AddRange(GitIgnoreRules.Translate("", text));

        foreach (var relative in IgnoreFiles())
        {
            if (Read(Path.Combine(folder, relative)) is not { } text) continue;

            var baseDir = relative.Contains('/') ? relative[..relative.LastIndexOf('/')] : "";
            patterns.AddRange(GitIgnoreRules.Translate(baseDir, text));
        }

        return [.. patterns.Distinct(StringComparer.Ordinal), .. TrackedExceptions()];
    }

    /// <summary>The paths git ignores now (a folder ignored whole once, with <c>/</c> at its end), at most <paramref name="max" />.</summary>
    public IReadOnlyList<string> IgnoredNow(int max)
    {
        var result = git.Run(folder, GitRunner.ShortLimit,
            ["ls-files", "-z", "--others", "--ignored", "--exclude-standard", "--directory"]);
        return result.Succeeded
            ? result.Output.Split('\0', StringSplitOptions.RemoveEmptyEntries).Order(StringComparer.Ordinal).Take(max).ToList()
            : [];
    }

    /// <summary>
    ///     The exceptions for the tracked files a rule matches (git lists them), with the folders on their way that the
    ///     rules ignore (git checks them, the index aside); none when git cannot tell.
    /// </summary>
    private IReadOnlyList<string> TrackedExceptions()
    {
        var tracked = git.Run(folder, GitRunner.ShortLimit, ["ls-files", "-z", "--cached", "--ignored", "--exclude-standard"]);
        if (!tracked.Succeeded) return [];

        var files = tracked.Output.Split('\0', StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal).ToList();
        if (files.Count == 0) return [];

        var folders = GitTrackedExceptions.Ancestors(files);
        var ignored = new HashSet<string>(StringComparer.Ordinal);
        if (folders.Count > 0)
        {
            // Exit 1: none of them ignored; 0: some, listed.
            var check = git.Run(folder, GitRunner.ShortLimit, ["check-ignore", "-z", "--no-index", "--stdin"],
                string.Join('\0', folders) + "\0");
            if (check.ExitCode is not (0 or 1)) return [];

            ignored.UnionWith(check.Output.Split('\0', StringSplitOptions.RemoveEmptyEntries));
        }

        return GitTrackedExceptions.Patterns(files, ignored);
    }

    /// <summary>The <c>.gitignore</c> files git reads, top down (relative, <c>/</c> between parts).</summary>
    private IEnumerable<string> IgnoreFiles()
    {
        var result = git.Run(folder, GitRunner.ShortLimit,
            ["ls-files", "-z", "--cached", "--others", "--exclude-standard", "--", ":(glob).gitignore", ":(glob)**/.gitignore"]);
        return result.Succeeded
            ? result.Output.Split('\0', StringSplitOptions.RemoveEmptyEntries).Distinct()
                .OrderBy(path => path.Count(c => c == '/')).ThenBy(path => path, StringComparer.Ordinal)
            : [];
    }

    private string? InfoExclude()
    {
        var result = git.Run(folder, GitRunner.ShortLimit, ["rev-parse", "--path-format=absolute", "--git-path", "info/exclude"]);
        return result.Succeeded ? result.Output.Trim() : null;
    }

    /// <summary><c>core.excludesFile</c>, else git's default (<c>$XDG_CONFIG_HOME/git/ignore</c>, <c>~/.config/git/ignore</c>).</summary>
    private string? ExcludesFile()
    {
        var result = git.Run(folder, GitRunner.ShortLimit, ["config", "--path", "--get", "core.excludesFile"]);
        if (result.Succeeded && result.Output.Trim().Length > 0) return result.Output.Trim();

        var config = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } xdg
            ? xdg
            : Path.Combine(home ?? Host.HomeDirectory(), ".config");
        return Path.Combine(config, "git", "ignore");
    }

    private static string? Read(string file)
    {
        try
        {
            return File.Exists(file) ? File.ReadAllText(file) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
