using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.FolderSync.Models;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.FolderSync.Git;

/// <summary>
///     Runs git for the folder mappings: in a given folder, with an empty folder as its hooks folder (no hook of the
///     repository runs because of the tray), English messages, never a prompt, and optional locks off for what only
///     reads (an editor's git is not kept waiting).
/// </summary>
/// <param name="git">The git program.</param>
/// <param name="noHooks">An empty folder (<c>core.hooksPath</c>).</param>
/// <param name="runners">A command runner with the given time limit.</param>
/// <param name="environment">Variables every git gets (the exchange's ssh: <see cref="Mutagen.MutagenVariables.ForGit" />).</param>
public sealed class GitRunner(
    string git,
    string noHooks,
    Func<TimeSpan, ICommandRunner> runners,
    IReadOnlyDictionary<string, string?> environment)
{
    public static readonly TimeSpan ShortLimit = TimeSpan.FromSeconds(30);

    /// <summary>A push or fetch of a large repository's first exchange.</summary>
    public static readonly TimeSpan TransferLimit = TimeSpan.FromMinutes(15);

    /// <summary>What git printed and its exit code, whatever it was.</summary>
    public CommandResult Run(string folder, TimeSpan limit, IReadOnlyList<string> arguments, string? input = null)
    {
        Directory.CreateDirectory(noHooks);
        var variables = new Dictionary<string, string?>(environment)
        {
            ["LC_ALL"] = "C",
            ["LANGUAGE"] = "C",
            ["GIT_TERMINAL_PROMPT"] = "0",
            ["GIT_OPTIONAL_LOCKS"] = "0"
        };
        var spec = new ProcessStartSpec(git, ["-c", "core.hooksPath=" + noHooks, "-C", folder, .. arguments], variables, null);
        return runners(limit).Run(spec, input);
    }

    /// <summary>Git's output when it succeeded.</summary>
    /// <exception cref="GitException">Git failed (its last lines).</exception>
    public string Check(string folder, params string[] arguments)
    {
        return Check(folder, ShortLimit, arguments);
    }

    /// <exception cref="GitException">Git failed (its last lines).</exception>
    public string Check(string folder, TimeSpan limit, IReadOnlyList<string> arguments, string? input = null)
    {
        var result = Run(folder, limit, arguments, input);
        if (result.Succeeded) return result.Output;

        var text = (result.Error.Trim().Length > 0 ? result.Error : result.Output).Trim();
        var last = string.Join(" / ", text.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).TakeLast(3));
        throw new GitException($"git {arguments.FirstOrDefault()}: {last}");
    }
}
