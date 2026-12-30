namespace AgentsToolkit.Domain.Folders;

/// <summary>
///     What a mapping does not synchronize (decision 18; docs/remote-agents/measurements/s4-s5-folders.md): git's folders
///     and files always (<see cref="Always" />), then git's ignore rules as patterns, then the mapping's own patterns.
///     Patterns are Mutagen's (gitignore-like: <c>/</c> first anchors at the folder, <c>/</c> last matches folders only,
///     <c>*</c>, <c>**</c>, <c>!</c> first un-ignores what an earlier pattern ignored).
/// </summary>
public static class FolderIgnores
{
    /// <summary>
    ///     Never synchronized: <c>.git</c> folders, and a submodule's or worktree's <c>.git</c> file (Mutagen's own VCS
    ///     switch skips the folders only; a copied <c>.git</c> file breaks git on the server).
    /// </summary>
    public static readonly IReadOnlyList<string> Always = [".git"];

    /// <summary>
    ///     The own patterns proposed for a folder without git: build output and dependencies that differ per system,
    ///     editors' and systems' own files, and secrets.
    /// </summary>
    public static readonly IReadOnlyList<string> Default =
    [
        "node_modules/", "bin/", "obj/", "target/", "build/", "dist/", "out/", ".gradle/", ".next/", ".cache/",
        "__pycache__/", "*.pyc", ".venv/", "venv/", ".idea/", ".vs/", "*.swp", ".DS_Store", "Thumbs.db", "desktop.ini",
        ".env", ".env.*"
    ];

    /// <summary>Longest pattern accepted.</summary>
    public const int MaxLength = 1024;

    /// <summary>The list Mutagen gets: <see cref="Always" />, git's rules, the mapping's own patterns, in that order.</summary>
    public static IReadOnlyList<string> Effective(IReadOnlyList<string> gitIgnores, IReadOnlyList<string> own)
    {
        return [.. Always, .. gitIgnores, .. own];
    }

    /// <summary>
    ///     A pattern Mutagen accepts (its own checks, as far as they can be made here): one line of a sane length, not
    ///     empty, not <c>!</c> alone, not the folder itself (<c>/</c>), brackets closed.
    /// </summary>
    public static bool IsValid(string? pattern)
    {
        if (pattern is not { Length: > 0 and <= MaxLength } || pattern.Any(char.IsControl) || pattern.Trim().Length == 0)
            return false;

        var body = pattern[0] == '!' ? pattern[1..] : pattern;
        var trimmed = body.Trim('/');
        return trimmed.Length > 0 && trimmed != "." && Balanced(body);
    }

    /// <summary>Every <c>[</c> and <c>{</c> closed (an escaped one does not count), as Mutagen's matcher requires.</summary>
    private static bool Balanced(string pattern)
    {
        var square = 0;
        var curly = 0;
        for (var i = 0; i < pattern.Length; i++)
        {
            switch (pattern[i])
            {
                case '\\':
                    i++;
                    break;
                case '[':
                    square++;
                    break;
                case ']' when square > 0:
                    square--;
                    break;
                case '{':
                    curly++;
                    break;
                case '}' when curly > 0:
                    curly--;
                    break;
            }
        }

        return square == 0 && curly == 0;
    }
}
