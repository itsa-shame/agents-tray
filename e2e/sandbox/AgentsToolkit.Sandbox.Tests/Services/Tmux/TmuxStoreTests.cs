using AgentsToolkit.Sandbox.Services.Tmux;
using AgentsToolkit.Sandbox.Services.Tmux.Models;

namespace AgentsToolkit.Sandbox.Tests.Services.Tmux;

/// <summary>
///     The tmux stand-in's sessions with this build's emulator as their host: a session outlives its maker, shows what its
///     program prints, takes what is typed, detaches its clients, and ends with its program or when killed.
/// </summary>
public sealed class TmuxStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "at-tmux-" + Guid.NewGuid().ToString("N")[..8]);
    private readonly TmuxStore _store;
    private readonly string _host;

    public TmuxStoreTests()
    {
        _store = new TmuxStore(Path.Combine(_root, "sessions"));
        var emulator = Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "sandbox-emulator.exe" : "sandbox-emulator");
        _host = Path.Combine(_root, "bin", OperatingSystem.IsWindows() ? "tmux.exe" : "tmux");
        Directory.CreateDirectory(Path.GetDirectoryName(_host)!);
        File.Copy(emulator, _host);
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(_host, (UnixFileMode)0b111_101_101);
        // The emulator's own files beside it: a framework-dependent host loads the dll its build named from its folder.
        foreach (var file in Directory.EnumerateFiles(AppContext.BaseDirectory)
                     .Where(file => file.EndsWith(".dll", StringComparison.Ordinal) || file.EndsWith(".json", StringComparison.Ordinal)))
            File.Copy(file, Path.Combine(Path.GetDirectoryName(_host)!, Path.GetFileName(file)), true);
    }

    public void Dispose()
    {
        _store.KillAll();
        try
        {
            Directory.Delete(_root, true);
        }
        catch (IOException)
        {
            // A host is ending: the temp folder is cleaned later.
        }
    }

    [Fact]
    public async Task A_session_shows_its_programs_output_takes_typed_lines_and_ends_with_it()
    {
        var session = _store.New("launch1", "/home/agents-toolkit/projects/site", Echo(), _host, "claude", "main", Environment());

        Assert.True(session.ProgramPid > 0);
        Assert.True(await UntilAsync(() => _store.Screen("launch1").Contains("ready", StringComparison.Ordinal)));
        _store.Type("launch1", "hello there\n");
        Assert.True(await UntilAsync(() => _store.Screen("launch1").Contains("got hello there", StringComparison.Ordinal)));
        _store.Type("launch1", "exit\n");
        Assert.True(await UntilAsync(() => _store.Find("launch1") is null));
        Assert.Equal("claude", session.Agent);
    }

    [Fact]
    public async Task A_client_sees_the_screen_so_far_and_leaves_when_detached_or_the_session_is_killed()
    {
        _store.New("launch2", "/p", Echo(), _host, null, null, Environment());
        Assert.True(await UntilAsync(() => _store.Screen("launch2").Contains("ready", StringComparison.Ordinal)));

        var screen = new MemoryStream();
        var attached = new TmuxClient(_store, "launch2").RunAsync(screen, null, CancellationToken.None);
        await Task.Delay(300);
        _store.Detach("launch2");
        Assert.False(await attached.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Contains("ready", System.Text.Encoding.UTF8.GetString(screen.ToArray()), StringComparison.Ordinal);

        var again = new TmuxClient(_store, "launch2").RunAsync(new MemoryStream(), null, CancellationToken.None);
        Assert.True(_store.Kill("launch2"));
        Assert.True(await again.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Empty(_store.List());
    }

    /// <summary>A program that says it is ready, echoes each line it reads, and ends on <c>exit</c>.</summary>
    private static TmuxStart Echo()
    {
        return OperatingSystem.IsWindows()
            ? new TmuxStart(Path.Combine(System.Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"),
                ["-NoProfile", "-Command", "'ready'; while (($l = [Console]::In.ReadLine()) -ne 'exit') { if ($l) { 'got ' + $l } }"],
                Path.GetTempPath(), Environment())
            : new TmuxStart("/bin/sh", ["-c", "echo ready; while read l; do [ \"$l\" = exit ] && exit 0; echo \"got $l\"; done"],
                Path.GetTempPath(), Environment());
    }

    private static IReadOnlyDictionary<string, string?> Environment()
    {
        return System.Environment.GetEnvironmentVariables().Keys.Cast<string>()
            .ToDictionary(key => key, key => System.Environment.GetEnvironmentVariable(key), StringComparer.Ordinal);
    }

    private static async Task<bool> UntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100; i++)
        {
            if (condition()) return true;
            await Task.Delay(100);
        }

        return condition();
    }
}
