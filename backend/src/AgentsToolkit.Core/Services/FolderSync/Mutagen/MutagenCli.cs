using System.Text;
using System.Text.Json;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.FolderSync.Models;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.FolderSync.Mutagen;

/// <summary>
///     Mutagen's CLI with the tray's environment (<see cref="MutagenVariables" />): never starting a daemon of its own,
///     never reading the user's global configuration. A session is two-way-safe, skips VCS folders, and takes its ignore
///     patterns from a configuration file (a long list would not fit a Windows command line).
/// </summary>
/// <param name="runners">A command runner with the given time limit.</param>
/// <param name="configDir">Where a new session's configuration file is written for a moment.</param>
public sealed class MutagenCli(
    MutagenFiles files,
    IReadOnlyDictionary<string, string?> environment,
    Func<TimeSpan, ICommandRunner> runners,
    string configDir)
{
    /// <summary>A first session on a server installs Mutagen's agent there (10 s on a local network).</summary>
    private static readonly TimeSpan CreateLimit = TimeSpan.FromMinutes(3);

    private static readonly TimeSpan FlushLimit = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan ShortLimit = TimeSpan.FromSeconds(30);

    private const string NoDaemon = "unable to connect to daemon";

    /// <summary>Every session of the tray's data folder.</summary>
    /// <exception cref="MutagenException">No daemon answers, or the list does not read.</exception>
    public IReadOnlyList<MutagenSession> List()
    {
        var output = Run(ShortLimit, "sync", "list", "--template", "{{ json . }}");
        try
        {
            return MutagenJson.Sessions(output);
        }
        catch (JsonException error)
        {
            throw new MutagenException(MutagenFailureKind.Command, $"mutagen sync list: {error.Message}", error);
        }
    }

    /// <summary>
    ///     Whether no session of that name is left, asked after its end: only then may its copy on the server be deleted,
    ///     or a session still at work could carry the deletion here. A list that cannot be read is no such answer.
    /// </summary>
    public bool HasNone(string name)
    {
        try
        {
            return List().All(session => session.Name != name);
        }
        catch (MutagenException)
        {
            return false;
        }
    }

    /// <summary>Whether a daemon answers.</summary>
    public bool Answers()
    {
        return runners(ShortLimit).Run(Spec(["sync", "list", "--template", "{{ len . }}"])).Succeeded;
    }

    /// <exception cref="MutagenException">Mutagen refused or failed (its message).</exception>
    public void Create(MutagenSessionSpec spec)
    {
        Directory.CreateDirectory(configDir);
        var file = Path.Combine(configDir, spec.Name + ".yml");
        File.WriteAllText(file, Configuration(spec.Ignores));
        try
        {
            List<string> arguments = ["sync", "create", "--name", spec.Name];
            foreach (var (key, value) in spec.Labels) arguments.AddRange(["--label", key + "=" + value]);
            arguments.AddRange(["--mode", "two-way-safe", "--ignore-vcs", "--no-global-configuration",
                "--configuration-file", file, spec.Local, spec.Host + ":" + spec.Remote]);
            Run(CreateLimit, [.. arguments]);
        }
        finally
        {
            File.Delete(file);
        }
    }

    /// <summary>Waits for a full cycle of the session (both sides scanned, changes carried).</summary>
    public void Flush(string name)
    {
        Run(FlushLimit, "sync", "flush", name);
    }

    public void Pause(string name)
    {
        Run(ShortLimit, "sync", "pause", name);
    }

    public void Resume(string name)
    {
        Run(ShortLimit, "sync", "resume", name);
    }

    public void Terminate(string name)
    {
        Run(ShortLimit, "sync", "terminate", name);
    }

    /// <summary>Asks the daemon to end (its sessions stay in the data folder and resume with the next daemon).</summary>
    public void StopDaemon()
    {
        Run(ShortLimit, "daemon", "stop");
    }

    /// <summary>The configuration file of a session's ignores (YAML; each pattern a JSON string, which YAML reads too).</summary>
    public static string Configuration(IReadOnlyList<string> ignores)
    {
        var text = new StringBuilder("sync:\n  defaults:\n    ignore:\n      vcs: true\n      paths:\n");
        if (ignores.Count == 0) text.Append("        []\n");
        foreach (var pattern in ignores) text.Append("        - ").Append(Quoted(pattern)).Append('\n');
        return text.ToString();
    }

    /// <summary>A YAML double-quoted scalar: a backslash and a quote escaped (patterns hold no control characters).</summary>
    private static string Quoted(string pattern)
    {
        return "\"" + pattern.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
    }

    private string Run(TimeSpan limit, params string[] arguments)
    {
        var result = runners(limit).Run(Spec(arguments));
        if (result.Succeeded) return result.Output;

        var message = (result.Error.Trim().Length > 0 ? result.Error : result.Output).Trim();
        var kind = message.Contains(NoDaemon, StringComparison.Ordinal) ? MutagenFailureKind.Daemon : MutagenFailureKind.Command;
        throw new MutagenException(kind, $"mutagen {string.Join(' ', arguments.Take(2))}: {Last(message)}");
    }

    private ProcessStartSpec Spec(IReadOnlyList<string> arguments)
    {
        return new ProcessStartSpec(files.Executable, arguments, environment, null);
    }

    /// <summary>Mutagen's last lines (its error), without the status lines it draws with carriage returns.</summary>
    private static string Last(string message)
    {
        var lines = message.Split('\n').Select(line => line.Split('\r').Last().Trim()).Where(line => line.Length > 0).ToList();
        return string.Join(" / ", lines.TakeLast(3));
    }
}
