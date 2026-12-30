using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace AgentsToolkit.Domain.Config.Machines;

/// <summary>
///     A local folder and its copy on a server, kept in step (docs/remote-agents/PLAN.md, Folders): the files by Mutagen,
///     the history by git, ref by ref. Compared by value.
/// </summary>
/// <param name="LocalFolder">The folder on this computer, a full path.</param>
/// <param name="ServerFolder">The copy on the server, a full POSIX path (under the service user's projects folder).</param>
public sealed partial record FolderMapping(string MachineId, string LocalFolder, string ServerFolder)
{
    /// <summary>
    ///     The mapping's own ignore patterns as last confirmed (decision 18, docs/remote-agents/measurements/s4-s5-folders.md):
    ///     what comes after git's ignore rules, which are read from the folder each time (additions, and exceptions
    ///     starting with <c>!</c>); for a folder without git the whole list, the default one at first
    ///     (<see cref="Folders.FolderIgnores" />).
    /// </summary>
    public IReadOnlyList<string> Ignores { get; init; } = [];

    public LineEndingChoice LineEndings { get; init; } = LineEndingChoice.None;

    /// <summary>
    ///     Each ref's value at the last exchange (<c>HEAD</c>, <c>refs/heads/…</c>, <c>refs/tags/…</c> → object id): what
    ///     tells a change on one side from a change on both.
    /// </summary>
    public IReadOnlyDictionary<string, string> ExchangedRefs { get; init; } = NoRefs;

    public FolderMappingKey Key => new(MachineId, LocalFolder);

    /// <summary>More ignore patterns than this are dropped where they are read.</summary>
    public const int MaxIgnores = 1000;

    /// <summary>More exchanged refs than this are dropped where they are read.</summary>
    public const int MaxRefs = 2000;

    public const int MaxPatternLength = 1024;

    public const int MaxRefLength = 255;

    private const string Head = "HEAD";
    private const string RefsPrefix = "refs/";

    private static readonly IReadOnlyDictionary<string, string> NoRefs = new Dictionary<string, string>();

    public bool Equals(FolderMapping? other)
    {
        return other is not null && MachineId == other.MachineId && LocalFolder == other.LocalFolder &&
               ServerFolder == other.ServerFolder && LineEndings == other.LineEndings &&
               Ignores.SequenceEqual(other.Ignores) && ExchangedRefs.Count == other.ExchangedRefs.Count &&
               ExchangedRefs.All(entry =>
                   other.ExchangedRefs.TryGetValue(entry.Key, out var value) && value == entry.Value);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(MachineId, LocalFolder, ServerFolder, LineEndings, Ignores.Count, ExchangedRefs.Count);
    }

    /// <summary>A full POSIX path of a sane length, without control characters.</summary>
    public static bool IsServerFolder([NotNullWhen(true)] string? folder)
    {
        return folder is { Length: > 1 and <= ValueChecks.MaxFolderLength } && folder[0] == '/' &&
               !folder.Any(char.IsControl);
    }

    /// <summary>An ignore pattern: something on one line, of a sane length.</summary>
    public static bool IsPattern([NotNullWhen(true)] string? pattern)
    {
        return pattern is { Length: > 0 and <= MaxPatternLength } && !pattern.Any(char.IsControl) &&
               pattern.Trim().Length > 0;
    }

    /// <summary><c>HEAD</c>, or a name under <c>refs/</c> without spaces, control characters or <c>..</c>.</summary>
    public static bool IsRef([NotNullWhen(true)] string? name)
    {
        return name == Head || (name is { Length: <= MaxRefLength } && name.StartsWith(RefsPrefix, StringComparison.Ordinal) &&
                                name.Length > RefsPrefix.Length && !name.Contains("..", StringComparison.Ordinal) &&
                                !name.Any(c => char.IsControl(c) || char.IsWhiteSpace(c)));
    }

    /// <summary>A git object id: 40 (SHA-1) or 64 (SHA-256) lower-case hex digits.</summary>
    public static bool IsObjectId([NotNullWhen(true)] string? id)
    {
        return id is not null && ObjectIdPattern().IsMatch(id);
    }

    [GeneratedRegex(@"\A(?:[0-9a-f]{40}|[0-9a-f]{64})\z")]
    private static partial Regex ObjectIdPattern();
}
