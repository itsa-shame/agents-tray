using System.Diagnostics;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Domain.Memory;
using Xunit.Abstractions;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     Stage M3's done-when (docs/shared-memory/PLAN.md) through the local backend's API, against a server set up by
///     the setup flow, with the store's real builds: the store runs on this computer, its Linux build is sent to the
///     server, the server gets a key of its own and reaches the store through the port the relay forwards; the store's
///     program on the server, run as an agent's entries run it (the bridge, the hooks), reads and writes the store; a
///     link that is cut comes back and what the hooks queued meanwhile arrives; disabling removes the link and revokes
///     the key. Runs when <c>AGENTS_TOOLKIT_TEST_MEMORY_ARCHIVES</c> names a folder with this system's and the server's
///     pinned archives; without the variable it does nothing.
/// </summary>
[Trait("Needs", "Docker")]
[Trait("Needs", "MemoryArchive")]
public sealed class RemoteMemoryTests(ServerPackage package, ITestOutputHelper output) : IClassFixture<ServerPackage>
{
    private const string ArchivesVariable = "AGENTS_TOOLKIT_TEST_MEMORY_ARCHIVES";
    private const string Home = AgentStandIns.Home;
    private const string Memory = Home + "/.local/share/AgentsToolkit/memory";
    private const string Data = Memory + "/data";

    /// <summary>The store's program as the entries of a server's subscriptions name it.</summary>
    private const string Program = Memory + "/3.7.5/ai-memory --data-dir " + Data;

    private const string Project = Home + "/projects/demo-0a1b2c3d";
    private const string Session = "66666666-7777-4888-8999-aaaaaaaaaaaa";

    private static readonly TimeSpan Wait = TimeSpan.FromMinutes(4);

    [Fact]
    public async Task A_server_s_agents_reach_this_computer_s_store_through_the_relay()
    {
        if (Environment.GetEnvironmentVariable(ArchivesVariable) is not { Length: > 0 } archives)
        {
            output.WriteLine($"{ArchivesVariable} names no folder: nothing to do.");
            return;
        }

        using var local = new TempDir();
        try
        {
            await RunAsync(local, archives);
        }
        finally
        {
            // The store's wiki is a git repository, whose objects are read-only files: made writable so the scratch
            // folder can go (and so that its removal never hides why the test failed).
            foreach (var file in Directory.EnumerateFiles(local.Path, "*", SearchOption.AllDirectories))
                File.SetAttributes(file, FileAttributes.Normal);
        }
    }

    private async Task RunAsync(TempDir local, string archives)
    {
        using var loggers = OutputLoggers.For(output);
        var key = TestKey.Create(local.Combine("keys"));
        var password = TestKey.NewPassword();
        await using var server = await SetupServer.StartAsync("debian:12-slim", password, SudoKind.Classic, key.PublicKey);
        await using var backend = await TestBackend.StartAsync(local, package.Archives, loggers, memoryArchives: archives);
        var driver = new SetupDriver(backend, server, password, output);
        await driver.TrustHostKeyAsync();
        var probe = await driver.ProbeOkAsync(SetupServer.Admin);
        var machine = (await driver.SetUpAsync(probe.Session!, "Test server")).Machine!;
        await UntilAsync(async () => (await MachineAsync(backend, machine.Id))?.Connection?.IsConnected == true,
            "the server's link");

        // Before shared memory is enabled the server has nothing of it.
        Assert.False(await server.HoldsAsync($"test -e {Memory}"));

        // This computer's agents are the scratch home's: the entries go there, never into a real profile.
        var codex = Path.Combine(backend.Home, ".codex");
        Directory.CreateDirectory(codex);

        var watch = Stopwatch.StartNew();
        backend.Access.Give(machine.Id, "test", ServerAccessAnswer.Nothing with { Memory = true });
        await backend.Client.Memory.SetEnabledAsync(true);
        var linked = await LinkedAsync(backend, machine.Id);
        output.WriteLine($"linked {watch.Elapsed.TotalSeconds:0} s after enabling: {linked}");
        Assert.Equal("3.7.5", linked.Version);
        Assert.Contains("[mcp_servers.ai-memory]", await File.ReadAllTextAsync(Path.Combine(codex, "config.toml")),
            StringComparison.Ordinal);

        // The server holds its own key for the owner alone and the forwarded address; never this computer's root token.
        var listed = await AgentStandIns.AsServiceUserAsync(server, $"stat -c '%a %n' {Data}/auth-token {Data}/auth-header; cat {Data}/config.toml");
        output.WriteLine(listed);
        Assert.Contains($"600 {Data}/auth-token", listed, StringComparison.Ordinal);
        Assert.Contains("server_url = \"http://127.0.0.1:", listed, StringComparison.Ordinal);
        var serverKey = (await AgentStandIns.AsServiceUserAsync(server, $"cat {Data}/auth-token")).Trim();
        Assert.StartsWith("aim_", serverKey, StringComparison.Ordinal);
        var rootToken = (await File.ReadAllTextAsync(Path.Combine(backend.DataDir, "memory", "data", "auth-token"))).Trim();
        Assert.NotEqual(rootToken, serverKey);

        // A session starts there, as an agent's hooks would say: its folder becomes a project of the store, which the
        // session's tool calls are then about.
        await HookAsync(server, "session-start", "SessionStart", """ "source":"startup" """);
        await AgentStandIns.AsServiceUserAsync(server, $"cd {Project} && {Program} recover >/dev/null 2>&1; true");

        // The bridge, as an agent's MCP entry starts it: a page written there is found there, and is in this computer's store.
        var wrote = await BridgeAsync(server, "memory_write_page",
            """{"path":"notes/from-server.md","kind":"note","body":"The server writes through the relay."}""");
        Assert.Contains("page_id", wrote, StringComparison.Ordinal);
        var found = await BridgeAsync(server, "memory_query", """{"query":"relay"}""");
        Assert.Contains("notes/from-server.md", found, StringComparison.Ordinal);
        Assert.True(Directory.EnumerateFiles(Path.Combine(backend.DataDir, "memory", "data", "wiki"), "from-server.md",
            SearchOption.AllDirectories).Any());

        // The session's later events reach the store too.
        await HookAsync(server, "user-prompt-submit", "UserPromptSubmit", """ "prompt":"how do we deploy" """);
        await AgentStandIns.AsServiceUserAsync(server, $"cd {Project} && {Program} recover >/dev/null 2>&1; true");
        Assert.Equal(0, await SpoolAsync(server));

        // The link is cut: the relay's ssh ends on the server, the hooks queue, the bridge answers an error at once.
        var since = (await MachineAsync(backend, machine.Id))!.Connection!.Since;
        // The pattern does not match the shell that runs it.
        await server.RunAsync("pkill -f 'agents-toolkit-cli rela[y]' || true");
        await HookAsync(server, "user-prompt-submit", "UserPromptSubmit", """ "prompt":"asked while the link was down" """);
        // And comes back by itself (a link made after the cut one): the store answers again there, and what was
        // queued arrives.
        await UntilAsync(async () => (await MachineAsync(backend, machine.Id))?.Connection is { IsConnected: true } link &&
                                     link.Since > since, "a new link after the cut one");
        var back = await LinkedAsync(backend, machine.Id);
        Assert.True(back.Reachable);
        await AgentStandIns.AsServiceUserAsync(server, $"cd {Project} && {Program} recover >/dev/null 2>&1; true");
        await UntilAsync(async () => await SpoolAsync(server) == 0, "the queued events");
        Assert.Contains("notes/from-server.md", await BridgeAsync(server, "memory_query", """{"query":"relay"}"""),
            StringComparison.Ordinal);

        // Disabled: the link is removed there and the key no longer opens the store.
        await backend.Client.Memory.SetEnabledAsync(false);
        await UntilAsync(async () => (await MachineAsync(backend, machine.Id))?.Memory is { Connected: false },
            "the link's removal");
        Assert.False(await server.HoldsAsync($"test -e {Data}/auth-token"));
        Assert.True(await server.HoldsAsync($"test -x {Memory}/3.7.5/ai-memory"));
    }

    /// <summary>The machine's part once it holds the link and the store answers there.</summary>
    private async Task<MachineMemory> LinkedAsync(TestBackend backend, string machineId)
    {
        MachineMemory? last = null;
        await UntilAsync(async () =>
        {
            last = (await MachineAsync(backend, machineId))?.Memory;
            return last is { Connected: true, Reachable: true };
        }, () => $"the server's link to the store (last: {last})");
        return last!;
    }

    /// <summary>One tool call through the store's stdio bridge on the server, in the copy's folder; the answer's line.</summary>
    private async Task<string> BridgeAsync(SetupServer server, string tool, string arguments)
    {
        const string initialize =
            """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-03-26","capabilities":{},"clientInfo":{"name":"test","version":"1"}}}""";
        const string initialized = """{"jsonrpc":"2.0","method":"notifications/initialized"}""";
        var call = "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/call\",\"params\":{\"name\":\"" + tool +
                   "\",\"arguments\":" + arguments + "}}";
        var script = $"mkdir -p {Project} && cd {Project} && (printf '%s\\n' '{initialize}' '{initialized}' '{call}'; sleep 4) " +
                     $"| {Program} mcp-bridge --no-session-id 2>/dev/null | grep '\"id\":2' | cut -c1-600";
        var answer = await AgentStandIns.AsServiceUserAsync(server, script);
        output.WriteLine($"{tool}: {answer.Trim()}");
        return answer;
    }

    private static Task HookAsync(SetupServer server, string hookEvent, string name, string extra)
    {
        var payload = "{" + $"\"session_id\":\"{Session}\",\"cwd\":\"{Project}\",\"hook_event_name\":\"{name}\"," +
                      extra.Trim() + "}";
        return AgentStandIns.AsServiceUserAsync(server,
            $"mkdir -p {Project} && cd {Project} && printf '%s' '{payload}' | {Program} hook --event {hookEvent} --agent codex >/dev/null 2>&1; true");
    }

    /// <summary>How many events the hooks hold queued on the server.</summary>
    private static async Task<int> SpoolAsync(SetupServer server)
    {
        var count = await AgentStandIns.AsServiceUserAsync(server, $"ls {Data}/hook-spool 2>/dev/null | grep -c json; true");
        return int.Parse(count.Trim());
    }

    private static async Task<AgentsToolkit.Domain.Config.Machines.Machine?> MachineAsync(TestBackend backend, string machineId)
    {
        return (await backend.Client.Machines.ListAsync()).FirstOrDefault(machine => machine.Id == machineId);
    }

    private static Task UntilAsync(Func<Task<bool>> condition, string what)
    {
        return UntilAsync(condition, () => what);
    }

    private static async Task UntilAsync(Func<Task<bool>> condition, Func<string> what)
    {
        var watch = Stopwatch.StartNew();
        while (!await condition())
        {
            if (watch.Elapsed > Wait) throw new TimeoutException($"{what()} did not come in {Wait.TotalMinutes:0} min");

            await Task.Delay(500);
        }
    }
}
