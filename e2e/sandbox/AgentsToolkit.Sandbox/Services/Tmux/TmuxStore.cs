using System.Diagnostics;
using System.Text.Json;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.Tmux.Models;
using AgentsToolkit.Sandbox.Storage.Servers;

namespace AgentsToolkit.Sandbox.Services.Tmux;

/// <summary>
///     The tmux stand-in's sessions on a fake server, kept as files (<c>&lt;server&gt;/tmux/sessions/</c>) so the stand-in's
///     every process — an attaching ssh, the <c>tmux</c> command, a played backend — sees the same ones: per session its
///     record (<c>.json</c>), the program's screen text so far (<c>.screen</c>), what was typed into it (<c>.input</c>), a
///     detach request (<c>.detach</c>) and its exit code once it ended (<c>.exit</c>). A session lives in a host process of
///     its own (<see cref="TmuxSessionHost" />) started away from whoever made it, so it outlives the connection.
/// </summary>
public sealed class TmuxStore(string folder)
{
    public string Folder { get; } = folder;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan StartLimit = TimeSpan.FromSeconds(15);

    public static TmuxStore For(FakeServer server)
    {
        return new TmuxStore(Path.Combine(server.TmuxDir, "sessions"));
    }

    public string RecordFile(string name) => Path.Combine(Folder, name + ".json");

    public string ScreenFile(string name) => Path.Combine(Folder, name + ".screen");

    public string InputFile(string name) => Path.Combine(Folder, name + ".input");

    public string DetachFile(string name) => Path.Combine(Folder, name + ".detach");

    public string StartFile(string name) => Path.Combine(Folder, name + ".start.json");

    public string ExitFile(string name) => Path.Combine(Folder, name + ".exit");

    /// <summary>The session when it runs (its host is alive); null otherwise.</summary>
    public TmuxSession? Find(string name)
    {
        var file = RecordFile(name);
        if (!File.Exists(file)) return null;

        try
        {
            var session = JsonSerializer.Deserialize<TmuxSession>(SharedFile.ReadAllText(file), Json);
            return session is not null && Alive(session.HostPid) ? session : null;
        }
        catch (Exception error) when (error is IOException or JsonException)
        {
            return null;
        }
    }

    public IReadOnlyList<TmuxSession> List()
    {
        return Directory.Exists(Folder)
            ? Directory.EnumerateFiles(Folder, "*.json").Where(file => !file.EndsWith(".start.json", StringComparison.Ordinal))
                .Select(file => Find(Path.GetFileNameWithoutExtension(file))).OfType<TmuxSession>()
                .OrderBy(session => session.Created, StringComparer.Ordinal).ToList()
            : [];
    }

    /// <summary>A new session's host started with what it runs; the session once its program runs.</summary>
    /// <param name="host">The tmux stand-in's executable, which hosts the session.</param>
    /// <exception cref="TimeoutException">The program did not start.</exception>
    public TmuxSession New(string name, string folder, TmuxStart start, string host, string? agent, string? account,
        IReadOnlyDictionary<string, string?> hostEnvironment)
    {
        Directory.CreateDirectory(Folder);
        foreach (var stale in new[] { ScreenFile(name), InputFile(name), DetachFile(name), ExitFile(name) }) SharedFile.TryDelete(stale);
        SharedFile.WriteAllTextAtomic(StartFile(name), JsonSerializer.Serialize(start, Json));
        var session = new TmuxSession(name, 0, folder, [start.File, .. start.Arguments],
            DateTime.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture)) { Agent = agent, Account = account };
        SharedFile.WriteAllTextAtomic(RecordFile(name), JsonSerializer.Serialize(session, Json));
        var pid = DetachedProcess.Start(host, [TmuxSessionHost.Switch, Folder, name], hostEnvironment, start.Folder);
        Change(name, recorded => recorded with { HostPid = pid });
        var deadline = DateTime.UtcNow + StartLimit;
        while (DateTime.UtcNow < deadline)
        {
            if (Find(name) is { ProgramPid: > 0 } started) return started;
            if (File.Exists(ExitFile(name)) || !Alive(pid)) break;
            Thread.Sleep(50);
        }

        throw new TimeoutException($"the session {name} did not start its program");
    }

    /// <summary>The host's record of the program it started.</summary>
    public void Started(string name, int programPid)
    {
        Change(name, session => session with { ProgramPid = programPid });
    }

    /// <summary>The session ended: its exit code kept, its record gone.</summary>
    public void Ended(string name, int code)
    {
        File.WriteAllText(ExitFile(name), code.ToString(System.Globalization.CultureInfo.InvariantCulture));
        SharedFile.TryDelete(RecordFile(name));
        SharedFile.TryDelete(StartFile(name));
    }

    /// <summary>The session's program and host ended; whether it ran.</summary>
    public bool Kill(string name)
    {
        if (Find(name) is not { } session) return false;

        foreach (var pid in new[] { session.ProgramPid, session.HostPid }.Where(pid => pid > 0)) KillTree(pid);
        Ended(name, 1);
        return true;
    }

    /// <summary>Every session killed; how many ran.</summary>
    public int KillAll()
    {
        return List().Count(session => Kill(session.Name));
    }

    public string Screen(string name)
    {
        return File.Exists(ScreenFile(name)) ? SharedFile.ReadAllText(ScreenFile(name)) : "";
    }

    /// <summary>Text typed into the session (the host passes it to the program's input).</summary>
    public void Type(string name, string text)
    {
        Directory.CreateDirectory(Folder);
        using var stream = new FileStream(InputFile(name), FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
        stream.Write(System.Text.Encoding.UTF8.GetBytes(text));
    }

    /// <summary>Asks every client attached to the session to detach (as tmux's detach-client does).</summary>
    public void Detach(string name)
    {
        File.WriteAllText(DetachFile(name), DateTime.UtcNow.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>The record changed under its lock (the host and its maker both write it).</summary>
    private void Change(string name, Func<TmuxSession, TmuxSession> change)
    {
        using var held = FileLock.For(RecordFile(name));
        var session = JsonSerializer.Deserialize<TmuxSession>(SharedFile.ReadAllText(RecordFile(name)), Json)!;
        SharedFile.WriteAllTextAtomic(RecordFile(name), JsonSerializer.Serialize(change(session), Json));
    }

    public static bool Alive(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return !process.HasExited;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException)
        {
            return false;
        }
    }

    private static void KillTree(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            process.Kill(true);
            process.WaitForExit(5000);
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Gone already.
        }
    }
}
