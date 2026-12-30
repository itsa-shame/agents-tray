using System.Diagnostics;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Protocol;
using AgentsToolkit.Sandbox.Storage.Servers;

namespace AgentsToolkit.Sandbox.Services.ServerBackend;

/// <summary>
///     A played server backend's copies of local folders (docs/protocol/methods.md, "A server's copies"), with real git on
///     the fake home's <c>~/projects/&lt;name&gt;</c>: made and set up (init, shallow pushes accepted, the identity and line
///     endings asked for), their refs read (<c>HEAD</c>, branches, tags, an open operation), moved with their old values
///     as guards and the index reset when the checked-out branch moved, the incoming refs emptied, a path set aside, a
///     copy removed. A port of Core's ServerCopies and GitRepository, kept to what the exchange reads.
/// </summary>
public sealed class PlayedCopies(FakeServer server, string git)
{
    private const string Zero = "0000000000000000000000000000000000000000";
    private const string Incoming = "refs/agents-tray/in/";
    private static readonly string[] OpenOperations = ["rebase-merge", "rebase-apply", "MERGE_HEAD", "CHERRY_PICK_HEAD", "REVERT_HEAD"];

    /// <summary>The copy's folder as the server names it.</summary>
    public string Prepare(string name, CopySetup setup)
    {
        var folder = Folder(name);
        Directory.CreateDirectory(folder);
        if (!setup.Repository) return ServerPaths.ToServer(server, folder);

        if (!Directory.Exists(Path.Combine(folder, ".git"))) Check(folder, "init", "-q");
        Check(folder, "config", "receive.shallowUpdate", "true");
        if (setup.UserName is { Length: > 0 } user) Check(folder, "config", "user.name", user);
        if (setup.UserEmail is { Length: > 0 } email) Check(folder, "config", "user.email", email);
        if (setup.LineEndings == LineEndingChoice.Crlf) Check(folder, "config", "core.autocrlf", "true");
        else Run(folder, "config", "--unset", "core.autocrlf");
        return ServerPaths.ToServer(server, folder);
    }

    public CopyRefs Refs(string name)
    {
        var folder = Existing(name);
        var refs = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in Check(folder, "for-each-ref", "--format=%(objectname) %(refname)", "refs/heads", "refs/tags")
                     .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var space = line.IndexOf(' ');
            if (space > 0) refs[line[(space + 1)..]] = line[..space];
        }

        var symbolic = Run(folder, "symbolic-ref", "-q", "HEAD");
        if (symbolic.Code == 0)
        {
            if (refs.ContainsKey(symbolic.Output.Trim())) refs[CopyRefs.Head] = CopyRefs.SymbolicPrefix + symbolic.Output.Trim();
        }
        else if (Run(folder, "rev-parse", "-q", "--verify", "HEAD") is { Code: 0 } detached)
        {
            refs[CopyRefs.Head] = detached.Output.Trim();
        }

        var gitDir = Path.Combine(folder, ".git");
        return new CopyRefs(refs) { Busy = OpenOperations.FirstOrDefault(open => Path.Exists(Path.Combine(gitDir, open))) };
    }

    public RefMovesOutcome Move(string name, IReadOnlyList<RefMove> moves)
    {
        var folder = Existing(name);
        var head = Run(folder, "symbolic-ref", "-q", "HEAD") is { Code: 0 } branch ? branch.Output.Trim() : null;
        var moved = new List<string>();
        var refused = new List<string>();
        foreach (var move in moves.OrderBy(move => move.Ref == CopyRefs.Head))
            (MoveOne(folder, name, move) ? moved : refused).Add(move.Ref);

        if (moved.Contains(CopyRefs.Head) || (head is not null && moved.Contains(head))) Check(folder, "reset", "-q", "--mixed");
        var incoming = Check(folder, "for-each-ref", "--format=delete %(refname)", Incoming);
        if (incoming.Trim().Length > 0) RunWithInput(folder, incoming, "update-ref", "--stdin");
        return new RefMovesOutcome(moved, refused);
    }

    /// <summary>The path moved into <c>~/.local/share/AgentsToolkit/folders/aside/&lt;name&gt;/&lt;time&gt;/</c>; where it went.</summary>
    public string SetAside(string name, string path)
    {
        var folder = Existing(name);
        if (path.Length == 0 || path.StartsWith('/') || path.Split('/').Contains(".."))
            throw new BackendException(BackendErrorCode.InvalidArgument, $"Not a path in the copy: {path}");

        var source = Path.Combine(folder, path.Replace('/', Path.DirectorySeparatorChar));
        var target = Path.Combine(server.Home, ".local", "share", "AgentsToolkit", "folders", "aside", name,
            DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff", System.Globalization.CultureInfo.InvariantCulture),
            path.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        if (Directory.Exists(source)) Directory.Move(source, target);
        else if (File.Exists(source)) File.Move(source, target);
        return ServerPaths.ToServer(server, target);
    }

    public void Remove(string name)
    {
        var folder = Folder(name);
        if (!Directory.Exists(folder)) return;

        foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(folder, true);
    }

    private bool MoveOne(string folder, string name, RefMove move)
    {
        if (move.Ref == CopyRefs.Head)
        {
            if (Refs(name).Refs.GetValueOrDefault(CopyRefs.Head) != move.From || move.To is null) return false;

            return move.To.StartsWith(CopyRefs.SymbolicPrefix, StringComparison.Ordinal)
                ? Run(folder, "symbolic-ref", CopyRefs.Head, move.To[CopyRefs.SymbolicPrefix.Length..]).Code == 0
                : Run(folder, "update-ref", "--no-deref", CopyRefs.Head, move.To).Code == 0;
        }

        return (move.To is null
            ? Run(folder, "update-ref", "-d", move.Ref, move.From ?? "")
            : Run(folder, "update-ref", move.Ref, move.To, move.From ?? Zero)).Code == 0;
    }

    private string Folder(string name)
    {
        return ServerFolders.IsName(name)
            ? Path.Combine(server.Home, ServerFolders.ProjectsFolder, name)
            : throw new BackendException(BackendErrorCode.InvalidArgument, $"Not the name of a folder's copy: {name}");
    }

    private string Existing(string name)
    {
        var folder = Folder(name);
        return Directory.Exists(folder)
            ? folder
            : throw new BackendException(BackendErrorCode.Failed, $"The copy {name} is not on this server.");
    }

    private string Check(string folder, params string[] arguments)
    {
        var result = Run(folder, arguments);
        return result.Code == 0
            ? result.Output
            : throw new BackendException(BackendErrorCode.Failed, $"git {string.Join(' ', arguments.Take(2))}: {result.Error.Trim()}");
    }

    private (int Code, string Output, string Error) Run(string folder, params string[] arguments)
    {
        return RunWithInput(folder, null, arguments);
    }

    private (int Code, string Output, string Error) RunWithInput(string folder, string? input, params string[] arguments)
    {
        var info = new ProcessStartInfo(git)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true,
            RedirectStandardError = true, WorkingDirectory = folder
        };
        foreach (var argument in (string[])["-c", "core.hooksPath=" + (OperatingSystem.IsWindows() ? "NUL" : "/dev/null"), .. arguments])
            info.ArgumentList.Add(argument);
        info.Environment["GIT_TERMINAL_PROMPT"] = "0";
        info.Environment["LC_ALL"] = "C";
        using var process = Process.Start(info) ?? throw new BackendException(BackendErrorCode.Failed, "git did not start");
        if (input is not null) process.StandardInput.Write(input);
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        return (process.ExitCode, output.Result, error.Result);
    }
}
