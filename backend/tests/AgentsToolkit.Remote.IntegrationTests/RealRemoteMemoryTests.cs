using System.Diagnostics;
using System.Runtime.Versioning;
using System.Text;
using System.Text.Json.Nodes;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Memory;
using Microsoft.Extensions.Logging;
using Xunit.Abstractions;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     Stage M3 on a real machine (docs/shared-memory/PLAN.md), named by <see cref="RealServer" />'s variables, with the
///     store's real builds in the folder <c>AGENTS_TOOLKIT_TEST_MEMORY_ARCHIVES</c> names (without either the test does
///     nothing): set up with Codex's CLI, a repository with a remote mapped through the local backend's API with the
///     real Mutagen, shared memory enabled. The copy on the server is filed under the project its local folder has;
///     the store's program there, run as an agent's entries run it, reads and writes this computer's store; a forward
///     refused because its port is taken gets another port; disabling removes the link. Cleaned fully at the end and
///     compared with the machine before.
/// </summary>
[Trait("Needs", "Server")]
[Trait("Needs", "MemoryArchive")]
[Collection(ServerCollection.Name)]
[SupportedOSPlatform("windows")]
public sealed class RealRemoteMemoryTests(ServerPackage package, ITestOutputHelper output)
{
    private const string ArchivesVariable = "AGENTS_TOOLKIT_TEST_MEMORY_ARCHIVES";
    private const string Memory = RealServerChecks.Home + "/.local/share/AgentsToolkit/memory";
    private const string Data = Memory + "/data";
    private const string Program = Memory + "/3.7.5/ai-memory --data-dir " + Data;
    private const string Routes = RealServerChecks.Home + "/.ai-memory.toml";
    private const string CodexHome = RealServerChecks.Home + "/.codex";

    /// <summary>The service user's home for the store's program, which looks for its routes there.</summary>
    private const string AtHome = "export HOME=" + RealServerChecks.Home + "; ";

    /// <summary>The store's project of the local folder: its remote's path with '-' for '/'.</summary>
    private const string Project = "acme-site";

    private const string Session = "77777777-8888-4999-8aaa-bbbbbbbbbbbb";

    private static readonly TimeSpan Wait = TimeSpan.FromMinutes(4);

    [Fact]
    public async Task A_real_server_s_copy_reaches_this_computer_s_store_under_its_local_project()
    {
        if (!OperatingSystem.IsWindows()) return;

        using var log = RunLog.Open(output);
        using var loggers = OutputLoggers.For(log.AsOutput());
        using var server = RealServer.FromEnvironment(loggers.CreateLogger<RealRemoteMemoryTests>());
        if (server is null || Environment.GetEnvironmentVariable(ArchivesVariable) is not { Length: > 0 } archives)
        {
            output.WriteLine($"{RealServer.AddressVariable} and {ArchivesVariable} name no server and no archives: nothing to do.");
            return;
        }

        using var local = new TempDir();
        using var writable = new Writable(local.Path);
        await using var backend = await TestBackend.StartAsync(local, package.Archives, loggers, memoryArchives: archives);
        var run = await RealRun.StartAsync(server, backend, local, loggers, log, [AgentKind.Codex]);
        var (key, probe) = await log.StageAsync("host key, key, probe", run.ProbeAsync);
        var machine = await log.StageAsync("setUp with Codex", () => run.SetUpAsync(probe, key, false));
        var repo = TestRepo.Create(local.Combine("Projects", "site"), 20);
        repo.Git("remote", "add", "origin", "https://github.com/acme/site.git");
        var mapped = false;
        try
        {
            await log.StageAsync("connected", () => UntilAsync(
                async () => (await MachineAsync(backend, machine.Id))?.Connection?.IsConnected == true, "the link"));
            var site = new FolderDriver(backend, server, machine.Id, repo, log.AsOutput());
            await log.StageAsync("mapped, first pass", async () =>
            {
                mapped = true;
                await site.MapAsync(FolderDriver.Defaults);
                await site.UntilAsync(state => state.Activity == FolderActivity.InStep, TimeSpan.FromMinutes(10));
            });
            // Codex's folder as its first start leaves it: the entries go only into a folder that is there.
            await site.OnServerAsync($"mkdir -p {CodexHome}");

            var first = await log.StageAsync("shared memory enabled, the server linked", async () =>
            {
                var watch = Stopwatch.StartNew();
                backend.Access.Give(machine.Id, "test", ServerAccessAnswer.Nothing with { Memory = true });
                await backend.Client.Memory.SetEnabledAsync(true);
                var linked = await LinkedAsync(backend, machine.Id);
                log.Line($"linked {watch.Elapsed.TotalSeconds:0} s after enabling: {linked}");
                return linked;
            });
            Assert.Equal("3.7.5", first.Version);

            await log.StageAsync("the copy's route names the local folder's project", () => RoutedAsync(site, log));
            await log.StageAsync("the store's program on the server reads and writes this computer's store",
                () => ReadsAndWritesAsync(site, backend, log));
            await log.StageAsync("a forward refused because its port is taken gets another port",
                () => PortTakenAsync(site, server, backend, machine, log));
            await log.StageAsync("the server's Codex folder carries the store's entries", () => EntriesAsync(site, log));

            await log.StageAsync("disabled: the link is removed there", async () =>
            {
                await backend.Client.Memory.SetEnabledAsync(false);
                await UntilAsync(async () => (await MachineAsync(backend, machine.Id))?.Memory is { Connected: false },
                    "the link's removal");
                Assert.Equal("gone", (await site.OnServerAsync($"test -e {Data}/auth-token || echo gone")).Trim());
                Assert.Equal("gone", (await site.OnServerAsync($"test -e {Routes} || echo gone")).Trim());
                Assert.Equal("", (await site.OnServerAsync(
                    $"grep -l ai-memory {CodexHome}/config.toml {CodexHome}/hooks.json 2>/dev/null; true")).Trim());
            });
        }
        finally
        {
            // The mapping goes before the server is cleaned: a sync left behind would take the copy's end for deletions.
            if (mapped)
                await log.StageAsync("unmapped", async () =>
                {
                    try
                    {
                        await backend.Client.Folders.UnmapAsync(machine.Id, repo.Folder, true);
                    }
                    catch (Exception error) when (error is not OperationCanceledException)
                    {
                        log.Line($"the folder was not unmapped: {error.Message}");
                    }
                });
            await log.StageAsync("full clean through the helper", () => run.FullCleanThroughHelperAsync(machine, key));
        }
    }

    /// <summary>The service user's routes file names the copy with the project this computer's store has for the folder.</summary>
    private static async Task RoutedAsync(FolderDriver site, RunLog log)
    {
        var routes = await site.OnServerAsync($"cat {Routes}");
        log.Line("routes: " + routes.ReplaceLineEndings(" | "));
        Assert.Contains($"[routes.path.\"{site.Copy}\"]", routes, StringComparison.Ordinal);
        Assert.Contains($"route_project = \"{Project}\"", routes, StringComparison.Ordinal);
        // The copy's own name is another one: without the route the server's sessions would be a project of their own.
        Assert.NotEqual(Project, Path.GetFileName(site.Copy));
    }

    private static async Task ReadsAndWritesAsync(FolderDriver site, TestBackend backend, RunLog log)
    {
        // The server holds its own key for the owner alone; never this computer's root token.
        var listed = await site.OnServerAsync($"stat -c \"%a %n\" {Data}/auth-token; grep server_url {Data}/config.toml");
        log.Line(listed.ReplaceLineEndings(" | "));
        Assert.Contains($"600 {Data}/auth-token", listed, StringComparison.Ordinal);
        // The key's file ends without a line break: one is added, or the wrapper's exit line would join the key's.
        var serverKey = (await site.OnServerAsync($"cat {Data}/auth-token; echo")).Trim();
        Assert.StartsWith("aim_", serverKey, StringComparison.Ordinal);
        var memory = Path.Combine(backend.DataDir, "memory", "data");
        Assert.NotEqual((await File.ReadAllTextAsync(Path.Combine(memory, "auth-token"))).Trim(), serverKey);

        // A session starts in the copy, as an agent's hooks would say; its tool calls are then about its project.
        await HookAsync(site, "session-start", "SessionStart", "\"source\":\"startup\"");
        await site.OnServerAsync($"{AtHome}{Program} recover >/dev/null 2>&1; true");
        var wrote = await BridgeAsync(site, log, "memory_write_page",
            "{\"path\":\"notes/from-server.md\",\"kind\":\"note\",\"body\":\"The real server writes through the relay.\"}");
        Assert.Contains("page_id", wrote, StringComparison.Ordinal);
        Assert.Contains("notes/from-server.md", await BridgeAsync(site, log, "memory_query", "{\"query\":\"relay\"}"),
            StringComparison.Ordinal);

        // The page is in this computer's store, under the local folder's project and not one named after the copy.
        var page = Directory.EnumerateFiles(Path.Combine(memory, "wiki"), "from-server.md", SearchOption.AllDirectories)
            .Single();
        var projectFolder = Directory.GetParent(Path.GetDirectoryName(page)!)!.FullName;
        var meta = await File.ReadAllTextAsync(Path.Combine(projectFolder, "_meta.md"));
        log.Line("the page's project: " + meta.ReplaceLineEndings(" | "));
        Assert.Contains(Project, meta, StringComparison.Ordinal);
        Assert.DoesNotContain(Path.GetFileName(site.Copy), meta, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Another program takes the forwarded port the moment the relay's ssh lets it go: the next link's forward is
    ///     refused, the store does not answer there, and the link after it uses a port of its own.
    /// </summary>
    private static async Task PortTakenAsync(FolderDriver site, RealServer server, TestBackend backend,
        ServerMachine machine, RunLog log)
    {
        var before = PortOf(backend, machine.Id);
        const string holder = """
                              import socket, sys, time
                              end = time.time() + 240
                              while time.time() < end:
                                  try:
                                      s = socket.socket()
                                      s.bind(("127.0.0.1", int(sys.argv[1])))
                                      s.listen(1)
                                      time.sleep(max(0, end - time.time()))
                                  except OSError:
                                      time.sleep(0.05)
                              """;
        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(holder.ReplaceLineEndings("\n")));
        await site.OnServerAsync($"echo {encoded} | base64 -d > /tmp/at-hold-port.py; " +
                                 $"setsid nohup python3 /tmp/at-hold-port.py {before} >/dev/null 2>&1 </dev/null &");
        try
        {
            Assert.NotEqual("", (await site.OnServerAsync("sleep 1; pgrep -f at-hold-port.p[y]; true")).Trim());
            var since = (await MachineAsync(backend, machine.Id))!.Connection!.Since;
            // The pattern does not match the shell that runs it.
            await server.RunAsync("pkill -f 'agents-toolkit-cli rela[y]' || true");
            await UntilAsync(async () => PortOf(backend, machine.Id) != before &&
                                         (await MachineAsync(backend, machine.Id)) is
                                         {
                                             Connection: { IsConnected: true } link, Memory: { Connected: true, Reachable: true }
                                         } && link.Since > since, "a link on another port");
            var after = PortOf(backend, machine.Id);
            log.Line($"the forwarded port: {before}, taken by another program, then {after}");
            Assert.Contains($"127.0.0.1:{after}", await site.OnServerAsync($"grep server_url {Data}/config.toml"),
                StringComparison.Ordinal);
            Assert.Contains("notes/from-server.md", await BridgeAsync(site, log, "memory_query", "{\"query\":\"relay\"}"),
                StringComparison.Ordinal);
        }
        finally
        {
            // Neither the pattern nor the file's name here matches this line itself, which pkill -f would end too.
            await site.OnServerAsync("pkill -f at-hold-por[t]; rm -f /tmp/at-hold-p*.py; true");
        }
    }

    /// <summary>The server's main Codex subscription is connected: its folder names the store's program, without an address.</summary>
    private static async Task EntriesAsync(FolderDriver site, RunLog log)
    {
        // A line break after each file: one that ends without it would take the wrapper's exit line into its last line.
        var entries = await site.OnServerAsync($"cat {CodexHome}/config.toml; echo");
        log.Line("codex config: " + entries.ReplaceLineEndings(" | "));
        Assert.Contains("[mcp_servers.ai-memory]", entries, StringComparison.Ordinal);
        Assert.Contains($"{Memory}/3.7.5/ai-memory", entries, StringComparison.Ordinal);
        Assert.DoesNotContain("127.0.0.1", entries, StringComparison.Ordinal);
        Assert.DoesNotContain("aim_", entries, StringComparison.Ordinal);
        var hooks = await site.OnServerAsync($"cat {CodexHome}/hooks.json; echo");
        Assert.Contains($"{Memory}/3.7.5/ai-memory", hooks, StringComparison.Ordinal);
        Assert.Contains("SessionStart", hooks, StringComparison.Ordinal);
        Assert.DoesNotContain("aim_", hooks, StringComparison.Ordinal);
    }

    /// <summary>The port the server's forward listens on, as this computer keeps it; 0 when none is kept.</summary>
    private static int PortOf(TestBackend backend, string machineId)
    {
        var file = Path.Combine(backend.DataDir, "memory", "servers.json");
        try
        {
            return File.Exists(file) && JsonNode.Parse(File.ReadAllText(file))?[machineId]?["port"] is { } port
                ? port.GetValue<int>()
                : 0;
        }
        catch (Exception error) when (error is IOException or System.Text.Json.JsonException)
        {
            // Being written: the next look reads it.
            return 0;
        }
    }

    /// <summary>The machine's part once it holds the link and the store answers there.</summary>
    private static async Task<MachineMemory> LinkedAsync(TestBackend backend, string machineId)
    {
        MachineMemory? last = null;
        await UntilAsync(async () =>
        {
            last = (await MachineAsync(backend, machineId))?.Memory;
            return last is { Connected: true, Reachable: true };
        }, () => $"the server's link to the store (last: {last})");
        return last!;
    }

    /// <summary>One tool call through the store's stdio bridge on the server, in the copy; the answer's line.</summary>
    private static async Task<string> BridgeAsync(FolderDriver site, RunLog log, string tool, string arguments)
    {
        const string initialize =
            """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-03-26","capabilities":{},"clientInfo":{"name":"test","version":"1"}}}""";
        const string initialized = """{"jsonrpc":"2.0","method":"notifications/initialized"}""";
        var call = "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/call\",\"params\":{\"name\":\"" + tool +
                   "\",\"arguments\":" + arguments + "}}";
        // The three messages travel as base64: the script is quoted once more on its way to the service user.
        var messages = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{initialize}\n{initialized}\n{call}\n"));
        var answer = await site.OnServerAsync($"{AtHome}(echo {messages} | base64 -d; sleep 4) | {Program} mcp-bridge --no-session-id " +
                                              "2>/dev/null | grep \"\\\"id\\\":2\" | cut -c1-600");
        log.Line($"{tool}: {answer.Trim()}");
        return answer;
    }

    private static Task HookAsync(FolderDriver site, string hookEvent, string name, string extra)
    {
        var payload = "{" + $"\"session_id\":\"{Session}\",\"cwd\":\"{site.Copy}\",\"hook_event_name\":\"{name}\"," + extra + "}";
        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(payload));
        return site.OnServerAsync(
            $"{AtHome}echo {encoded} | base64 -d | {Program} hook --event {hookEvent} --agent codex >/dev/null 2>&1; true");
    }

    private static async Task<ServerMachine?> MachineAsync(TestBackend backend, string machineId)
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

    /// <summary>Git's objects are read-only on Windows: made writable before the scratch folder is deleted.</summary>
    private sealed class Writable(string folder) : IDisposable
    {
        public void Dispose()
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
                File.SetAttributes(file, FileAttributes.Normal);
        }
    }
}
