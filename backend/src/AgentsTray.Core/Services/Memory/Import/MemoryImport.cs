using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Memory.Servers;
using AgentsTray.Core.Services.Memory.Store;
using AgentsTray.Domain.Memory;
using AgentsTray.Domain.Processes;

namespace AgentsTray.Core.Services.Memory.Import;

/// <summary>
///     The import of Claude Code's own memory into the shared memory (docs/shared-memory/PLAN.md, decision 11 and
///     stage M4): the notes of every Claude folder given, grouped by project and type for a preview, and the chosen
///     groups written as pages by the store's own program (<c>write-page</c>, which needs the running store). A note
///     becomes <c>imported/claude/&lt;name&gt;.md</c> in its project, a rule for a <c>feedback</c> note and a fact for
///     the others, tagged with its type; the store takes no date, so the page's last line says when the note was
///     written. The note files are only read.
/// </summary>
/// <param name="runner">Runs the store's program to its end.</param>
public sealed partial class MemoryImport(MemoryFiles files, ICommandRunner runner, MemoryImportLedger ledger)
{
    /// <summary>The store's default workspace, where this computer's projects are.</summary>
    private const string Workspace = "default";

    private const string Tag = "claude-memory";
    private const string PagePrefix = "imported/claude/";

    private readonly MemoryProjectNames _names = new(files, runner);

    /// <summary>What the Claude folders hold, by project, then by Claude Code's order of the types.</summary>
    public IReadOnlyList<MemoryImportGroup> Preview(IEnumerable<string> configDirs)
    {
        return Notes(configDirs)
            .GroupBy(note => (note.Project, note.Type))
            .Select(group => new MemoryImportGroup(group.Key.Project, group.Key.Type, group.Count(),
                group.Count(note => !ledger.Holds(note.SourceFile, Hash(Page(note))))))
            .OrderBy(group => group.Project, StringComparer.OrdinalIgnoreCase)
            .ThenBy(group => TypeOrder(group.Type))
            .ToList();
    }

    /// <summary>The notes of the chosen groups written into the store; one that is the same since its import is left.</summary>
    /// <exception cref="IOException">The record of what was imported cannot be written.</exception>
    public MemoryImportResult Import(IEnumerable<string> configDirs, IReadOnlyCollection<MemoryImportChoice> choices)
    {
        var chosen = choices.Select(choice => (choice.Project, choice.Type)).ToHashSet();
        var written = new List<KeyValuePair<string, string>>();
        int unchanged = 0, failed = 0;
        string? error = null;
        foreach (var note in Notes(configDirs).Where(note => chosen.Contains((note.Project, note.Type))))
        {
            var page = Page(note);
            var hash = Hash(page);
            if (ledger.Holds(note.SourceFile, hash))
            {
                unchanged++;
                continue;
            }

            var result = runner.Run(new ProcessStartSpec(files.Executable,
            [
                "--data-dir", files.DataDir, "write-page", "--workspace", Workspace, "--project", note.Project, "--path",
                PagePrefix + PageName(note) + ".md", "--kind", note.Type == "feedback" ? "rule" : "fact", "--tag", Tag,
                "--tag", note.Type, "--title", note.Name, "--body", "-"
            ], MemoryVariables.For(files), files.Root), page);
            if (result.Succeeded)
            {
                written.Add(KeyValuePair.Create(note.SourceFile, hash));
            }
            else
            {
                failed++;
                error ??= Failure(result.Error, result.ExitCode);
            }
        }

        if (written.Count > 0) ledger.Record(written);
        return new MemoryImportResult(written.Count, unchanged, failed) { Error = error };
    }

    /// <summary>The page a note becomes: its description, its text, and a last line that says where and when it is from.</summary>
    public static string Page(ClaudeMemoryNote note)
    {
        var text = new StringBuilder();
        if (note.Description.Length > 0) text.Append(note.Description).Append("\n\n");
        text.Append(note.Body.Replace("\r\n", "\n").Trim('\n')).Append("\n\n");
        text.Append(CultureInfo.InvariantCulture,
            $"_Imported from Claude Code's memory ({note.Type}), written {note.Written:yyyy-MM-dd}._\n");
        return text.ToString();
    }

    /// <summary>The page's file name: the note file's, in lower case, with '-' for what a path may not carry.</summary>
    public static string PageName(ClaudeMemoryNote note)
    {
        var name = Path.GetFileNameWithoutExtension(note.SourceFile).ToLowerInvariant();
        var safe = new string(name.Select(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' ? c : '-').ToArray()).Trim('-');
        return safe.Length > 0 ? safe : "note";
    }

    /// <summary>
    ///     The program's failure in one line: its error and the first cause it names. It prints
    ///     <c>Error: …</c>, then <c>Caused by:</c> with the causes numbered from the nearest one, each with advice
    ///     below it; the last line alone (<c>2: client error (Connect)</c>) tells nothing.
    /// </summary>
    public static string Failure(string error, int exitCode)
    {
        const string prefix = "Error: ";
        const string causedBy = "Caused by:";
        var lines = AnsiColour().Replace(error, "")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length == 0) return $"exit code {exitCode}";

        var first = lines[0].StartsWith(prefix, StringComparison.Ordinal) ? lines[0][prefix.Length..] : lines[0];
        var at = Array.FindIndex(lines, line => line.StartsWith(causedBy, StringComparison.Ordinal));
        if (at < 0) return first;

        var cause = lines[at][causedBy.Length..].Trim();
        if (cause.Length == 0 && at + 1 < lines.Length) cause = lines[at + 1];
        var number = cause.IndexOf(": ", StringComparison.Ordinal);
        if (number > 0 && cause[..number].All(char.IsAsciiDigit)) cause = cause[(number + 2)..];
        return cause.Length > 0 ? $"{first}: {cause}" : first;
    }

    [GeneratedRegex(@"\x1b\[[0-9;]*m")]
    private static partial Regex AnsiColour();

    private List<ClaudeMemoryNote> Notes(IEnumerable<string> configDirs)
    {
        // One answer per working folder: the store's program is asked once for each.
        var known = new Dictionary<string, string>(StringComparer.Ordinal);
        return configDirs.Distinct(StringComparer.Ordinal)
            .SelectMany(dir => ClaudeMemoryReader.Read(dir, (cwd, folderName) =>
            {
                if (cwd is null) return folderName;
                if (known.TryGetValue(cwd, out var project)) return project;

                project = Directory.Exists(cwd)
                    ? _names.Of(cwd)
                    : Path.GetFileName(Path.TrimEndingDirectorySeparator(cwd)) is { Length: > 0 } last ? last : folderName;
                known[cwd] = project;
                return project;
            }))
            .ToList();
    }

    private static int TypeOrder(string type)
    {
        var index = ClaudeMemoryNote.Types.ToList().IndexOf(type);
        return index < 0 ? ClaudeMemoryNote.Types.Count : index;
    }

    private static string Hash(string page)
    {
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(page)));
    }
}
