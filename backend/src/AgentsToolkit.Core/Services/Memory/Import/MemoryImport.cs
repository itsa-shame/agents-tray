using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Core.Services.Memory.Servers;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Memory.Import;

/// <summary>
///     The import of the agents' own memory into the shared memory (docs/shared-memory/PLAN.md, decision 11, stages
///     M4 and M7): the notes each agent's own reader finds in the folders given
///     (<see cref="Abstractions.IAgentMemorySource" />), grouped by agent, project and type for a preview, and the
///     chosen groups written as pages by the store's own program (<c>write-page</c>, which needs the running store).
///     A note becomes <c>imported/&lt;agent&gt;/&lt;name&gt;.md</c> in its project, a rule or a fact as its source
///     says, tagged with its agent and its type; the store takes no date, so the page's last line says when the note
///     was written. A note about no project goes to the store's project for all of them. The agents' files are only
///     read.
/// </summary>
/// <param name="runner">Runs the store's program to its end.</param>
public sealed partial class MemoryImport(MemoryFiles files, ICommandRunner runner, MemoryImportLedger ledger)
{
    /// <summary>The store's default workspace, where this computer's projects are.</summary>
    private const string Workspace = "default";

    private readonly MemoryProjectNames _names = new(files, runner);

    /// <summary>
    ///     What the folders hold: by agent, then what is about no project and the projects by name, then by the
    ///     agent's order of its types.
    /// </summary>
    public IReadOnlyList<MemoryImportGroup> Preview(IReadOnlyCollection<AgentMemoryFolder> folders)
    {
        return Notes(folders)
            .GroupBy(placed => (placed.Agent, placed.Project, placed.Note.Type))
            .Select(group => (Order: group.First().TypeOrder, Group: new MemoryImportGroup(group.Key.Agent,
                group.Key.Project, group.Key.Type, group.Count(),
                group.Count(placed => !ledger.Holds(placed.Note.Source, Hash(Page(placed.Product, placed.Note)))))))
            .OrderBy(item => AgentKinds.All.ToList().IndexOf(item.Group.Agent))
            // What is about no project first, then the projects by name.
            .ThenBy(item => item.Group.Project != MemoryImportGroup.AllProjects)
            .ThenBy(item => item.Group.Project, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Order)
            .Select(item => item.Group)
            .ToList();
    }

    /// <summary>The notes of the chosen groups written into the store; one that is the same since its import is left.</summary>
    /// <exception cref="IOException">The record of what was imported cannot be written.</exception>
    public MemoryImportResult Import(IReadOnlyCollection<AgentMemoryFolder> folders,
        IReadOnlyCollection<MemoryImportChoice> choices)
    {
        var chosen = choices.Select(choice => (choice.Agent, choice.Project, choice.Type)).ToHashSet();
        var written = new List<KeyValuePair<string, string>>();
        int unchanged = 0, failed = 0;
        string? error = null;
        foreach (var placed in Notes(folders).Where(placed => chosen.Contains((placed.Agent, placed.Project, placed.Note.Type))))
        {
            var note = placed.Note;
            var page = Page(placed.Product, note);
            var hash = Hash(page);
            if (ledger.Holds(note.Source, hash))
            {
                unchanged++;
                continue;
            }

            var agent = AgentKinds.Code(placed.Agent);
            var result = runner.Run(new ProcessStartSpec(files.Executable,
            [
                "--data-dir", files.DataDir, "write-page", "--workspace", Workspace, "--project", placed.Project, "--path",
                $"imported/{agent}/{PageName(note)}.md", "--kind", note.Rule ? "rule" : "fact", "--tag", agent + "-memory",
                "--tag", note.Type, "--title", note.Name, "--body", "-"
            ], MemoryVariables.For(files), files.Root), page);
            if (result.Succeeded)
            {
                written.Add(KeyValuePair.Create(note.Source, hash));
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
    /// <param name="product">The product whose memory the note is of (<see cref="Abstractions.IAgentMemorySource.Product" />).</param>
    public static string Page(string product, AgentMemoryNote note)
    {
        var text = new StringBuilder();
        if (note.Description.Length > 0) text.Append(note.Description).Append("\n\n");
        var body = note.Body.Replace("\r\n", "\n").Trim('\n');
        if (body.Length > 0) text.Append(body).Append("\n\n");
        text.Append(CultureInfo.InvariantCulture,
            $"_Imported from {product}'s memory ({note.Type}), written {note.Written:yyyy-MM-dd}._\n");
        return text.ToString();
    }

    /// <summary>The page's file name: the note's own, in lower case, with '-' for what a path may not carry.</summary>
    public static string PageName(AgentMemoryNote note)
    {
        var name = note.Slug.ToLowerInvariant();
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

        // The program may log lines of its own before the error.
        var told = Array.Find(lines, line => line.StartsWith(prefix, StringComparison.Ordinal));
        var first = told is null ? lines[0] : told[prefix.Length..];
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

    /// <summary>Every folder's notes, each with the store's project it goes to; a folder given twice is read once.</summary>
    private List<Placed> Notes(IReadOnlyCollection<AgentMemoryFolder> folders)
    {
        // One answer per working folder: the store's program is asked once for each.
        var known = new Dictionary<string, string>(StringComparer.Ordinal);
        var placed = new List<Placed>();
        foreach (var folder in folders.DistinctBy(folder => (folder.Agent, folder.Path)))
        {
            var types = folder.Source.Types.ToList();
            foreach (var note in folder.Source.Read(folder.Path))
            {
                var order = types.IndexOf(note.Type);
                placed.Add(new Placed(folder.Agent, folder.Source.Product, ProjectOf(note, known),
                    order < 0 ? types.Count : order, note));
            }
        }

        return placed;
    }

    /// <summary>
    ///     The store's project of a note: the one its working folder has when that folder is there, the folder's last
    ///     part when it is gone, and the note's own fallback when the agent recorded no folder.
    /// </summary>
    private string ProjectOf(AgentMemoryNote note, Dictionary<string, string> known)
    {
        if (note.WorkingFolder is not { } cwd) return note.FallbackProject;
        if (known.TryGetValue(cwd, out var project)) return project;

        project = Directory.Exists(cwd)
            ? _names.Of(cwd)
            : Path.GetFileName(Path.TrimEndingDirectorySeparator(cwd)) is { Length: > 0 } last ? last : note.FallbackProject;
        known[cwd] = project;
        return project;
    }

    private static string Hash(string page)
    {
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(page)));
    }

    /// <summary>A note with whose it is and where it goes.</summary>
    private sealed record Placed(AgentKind Agent, string Product, string Project, int TypeOrder, AgentMemoryNote Note);
}
