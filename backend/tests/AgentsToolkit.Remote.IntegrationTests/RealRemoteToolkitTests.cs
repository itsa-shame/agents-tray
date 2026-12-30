using System.Diagnostics;
using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Domain.Agents;
using Microsoft.Extensions.Logging;
using Xunit.Abstractions;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     Stage K5 on a real machine (docs/shared-toolkit/PLAN.md), named by <see cref="RealServer" />'s variables (without
///     them the test does nothing): set up with Claude Code, the shared toolkit enabled over this computer's main Claude
///     folder and the server's. The preview writes nothing there; the merge brings each side's skill to the other and
///     leaves a Windows-only MCP server here; an edit there arrives at the next poll and one here at once; a skill made
///     there while the link is down arrives once it is back; disabling lets the server go. Cleaned fully at the end and
///     compared with the machine before.
/// </summary>
[Trait("Needs", "Server")]
[Collection(ServerCollection.Name)]
[SupportedOSPlatform("windows")]
public sealed class RealRemoteToolkitTests(ServerPackage package, ITestOutputHelper output)
{
    private const string Home = RealServerChecks.Home;
    private const string ServerClaude = Home + "/.claude";
    private const string Owner = Home + "/.local/share/AgentsToolkit/toolkit/owner";

    private static readonly TimeSpan Wait = TimeSpan.FromMinutes(4);

    [Fact]
    public async Task A_real_server_s_claude_folder_follows_this_computer_s_toolkit_both_ways_and_after_a_cut_link()
    {
        if (!OperatingSystem.IsWindows()) return;

        using var log = RunLog.Open(output);
        using var loggers = OutputLoggers.For(log.AsOutput());
        using var server = RealServer.FromEnvironment(loggers.CreateLogger<RealRemoteToolkitTests>());
        if (server is null)
        {
            output.WriteLine($"{RealServer.AddressVariable} names no server: nothing to do.");
            return;
        }

        using var local = new TempDir();
        await using var backend = await TestBackend.StartAsync(local, package.Archives, loggers);
        var run = await RealRun.StartAsync(server, backend, local, loggers, log, [AgentKind.Claude]);
        var (key, probe) = await log.StageAsync("host key, key, probe", run.ProbeAsync);
        var machine = await log.StageAsync("setUp with Claude Code", () => run.SetUpAsync(probe, key, false));
        try
        {
            await log.StageAsync("connected", () => UntilAsync(
                async () => (await MachineAsync(backend, machine.Id))?.Connection?.IsConnected == true, "the link"));
            var claude = Path.Combine(backend.Home, ".claude");
            var serverFolder = machine.Id + "/main";

            await log.StageAsync("the preview names the server's folder and writes nothing there", async () =>
            {
                WriteSkill(claude, "review", "Review the diff.");
                WriteServers(Path.Combine(backend.Home, ".claude.json"));
                await WriteServerSkillAsync(server, "notes", "Keep notes.");
                var preview = await backend.Client.Toolkit.MergePreviewAsync(null, null, null);
                log.Line("preview: " + string.Join("; ", preview.Changes.Select(folder => folder.Folder + ": " +
                    string.Join(", ", folder.Changes.Select(change => $"{change.Change} {change.Kind}/{change.Name}" +
                                                                      (change.NotHere is { } why ? $" ({why})" : ""))))));
                Assert.Empty(preview.Conflicts);
                Assert.Contains(preview.Changes, folder => folder.Folder == serverFolder);
                Assert.False(await server.HoldsAsync($"test -e {Owner}"));
            });

            await log.StageAsync("enabled: each side's skill on the other, the Windows-only server left here", async () =>
            {
                backend.Access.Give(machine.Id, "test", new ServerAccessAnswer(["docs"], true, false, false));
                var merged = await backend.Client.Toolkit.EnableAsync(new Dictionary<string, string>());
                Assert.True(merged.Done);
                Assert.Contains(serverFolder, merged.Info!.Folders.Select(folder => folder.Folder));
                Assert.True(await server.HoldsAsync($"test -s {Owner}"));
                Assert.Contains("Review the diff.", await ServerSkillAsync(server, "review"), StringComparison.Ordinal);
                Assert.Contains("Keep notes.", await File.ReadAllTextAsync(SkillFile(claude, "notes")), StringComparison.Ordinal);
                var config = await AsServiceUserAsync(server, $"cat {Home}/.claude.json; echo");
                Assert.Contains("\"files\"", config, StringComparison.Ordinal);
                Assert.DoesNotContain("win-only", config, StringComparison.Ordinal);
            });

            await log.StageAsync("an edit there arrives here at the next poll, one here there at once", async () =>
            {
                var watch = Stopwatch.StartNew();
                await WriteServerSkillAsync(server, "notes", "Keep short notes.");
                await UntilAsync(async () => (await File.ReadAllTextAsync(SkillFile(claude, "notes")))
                    .Contains("Keep short notes.", StringComparison.Ordinal), "the server's edit here");
                log.Line($"the server's edit came in {watch.Elapsed.TotalSeconds:0} s");
                WriteSkill(claude, "review", "Review the tests too.");
                await UntilAsync(async () => (await ServerSkillAsync(server, "review"))
                    .Contains("Review the tests too.", StringComparison.Ordinal), "this computer's edit there");
            });

            await log.StageAsync("a skill made there while the link is down arrives once it is back", async () =>
            {
                var since = (await MachineAsync(backend, machine.Id))!.Connection!.Since;
                // The pattern does not match the shell that runs it.
                await server.RunAsync("pkill -f 'agents-toolkit-cli rela[y]' || true");
                await WriteServerSkillAsync(server, "late", "Made while the link was down.");
                await UntilAsync(async () => (await MachineAsync(backend, machine.Id))?.Connection is
                    { IsConnected: true } link && link.Since > since, "a new link after the cut one");
                await UntilAsync(() => Task.FromResult(File.Exists(SkillFile(claude, "late"))),
                    "the skill made while the link was down");
            });

            await log.StageAsync("disabled: the server lets this computer go and keeps its entries", async () =>
            {
                await backend.Client.Toolkit.DisableAsync();
                Assert.False(await server.HoldsAsync($"test -e {Owner}"));
                Assert.Contains("Review the tests too.", await ServerSkillAsync(server, "review"), StringComparison.Ordinal);
            });
        }
        finally
        {
            await log.StageAsync("full clean through the helper", () => run.FullCleanThroughHelperAsync(machine, key));
        }
    }

    private static string SkillFile(string folder, string name)
    {
        return Path.Combine(folder, "skills", name, "SKILL.md");
    }

    private static void WriteSkill(string folder, string name, string body)
    {
        var file = SkillFile(folder, name);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, $"---\nname: {name}\ndescription: The {name} skill\n---\n\n{body}\n");
    }

    /// <summary>A server every machine runs and one only Windows has (a program path of this system).</summary>
    private static void WriteServers(string file)
    {
        var servers = new JsonObject
        {
            ["files"] = new JsonObject { ["type"] = "stdio", ["command"] = "npx", ["args"] = new JsonArray("-y", "server-files") },
            ["win-only"] = new JsonObject { ["type"] = "stdio", ["command"] = @"C:\Tools\win-only.exe" }
        };
        File.WriteAllText(file, new JsonObject { ["mcpServers"] = servers }.ToJsonString());
    }

    /// <summary>A script run as the service user there (root's call through runuser); its stdout.</summary>
    private static Task<string> AsServiceUserAsync(RealServer server, string script)
    {
        return server.RunAsync($"runuser -u agents-toolkit -- sh -c '{script.Replace("'", "'\\''")}'");
    }

    private static Task WriteServerSkillAsync(RealServer server, string name, string body)
    {
        var folder = $"{ServerClaude}/skills/{name}";
        return AsServiceUserAsync(server,
            $"mkdir -p {folder} && printf '%s\\n' '---' 'name: {name}' 'description: The {name} skill' '---' '' '{body}' > {folder}/SKILL.md");
    }

    private static Task<string> ServerSkillAsync(RealServer server, string name)
    {
        return AsServiceUserAsync(server, $"cat {ServerClaude}/skills/{name}/SKILL.md 2>/dev/null; echo");
    }

    private static async Task<AgentsToolkit.Domain.Config.Machines.Machine?> MachineAsync(TestBackend backend, string machineId)
    {
        return (await backend.Client.Machines.ListAsync()).FirstOrDefault(machine => machine.Id == machineId);
    }

    private static async Task UntilAsync(Func<Task<bool>> condition, string what)
    {
        var watch = Stopwatch.StartNew();
        while (!await condition())
        {
            if (watch.Elapsed > Wait) throw new TimeoutException($"{what} did not come in {Wait.TotalMinutes:0} min");

            await Task.Delay(1000);
        }
    }
}
