using System.Diagnostics;
using System.Text.Json.Nodes;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Cli.Tests;
using Xunit.Abstractions;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     A server and the shared toolkit (docs/server-access/PLAN.md) through the local backend's API, against a server set up
///     by the setup flow: the first merge writes nothing there; what the user gave for a launch comes there and nothing
///     else (a Windows-only MCP server stays here), an edit here follows, one there never comes back; what is taken back
///     goes with its key, also when the link was down meanwhile; disabling lets the server go.
/// </summary>
[Trait("Needs", "Docker")]
public sealed class RemoteToolkitTests(ServerPackage package, ITestOutputHelper output) : IClassFixture<ServerPackage>
{
    private const string Home = AgentStandIns.Home;
    private const string ServerClaude = Home + "/.claude";
    private const string Owner = Home + "/.local/share/AgentsToolkit/toolkit/owner";

    private const string Key = "made-up-key-0123456789";

    /// <summary>A server's folders are read every minute while it is linked, and at once when its link comes up.</summary>
    private static readonly TimeSpan Wait = TimeSpan.FromMinutes(4);

    [Fact]
    public async Task A_server_gets_the_entries_it_was_given_gives_none_back_and_loses_them_when_they_are_taken_back()
    {
        using var local = new TempDir();
        using var loggers = OutputLoggers.For(output);
        var key = TestKey.Create(local.Combine("keys"));
        var password = TestKey.NewPassword();
        await using var server = await SetupServer.StartAsync("debian:12-slim", password, SudoKind.Classic, key.PublicKey);
        await using var backend = await TestBackend.StartAsync(local, package.Archives, loggers);
        var driver = new SetupDriver(backend, server, password, output);
        await driver.TrustHostKeyAsync();
        var probe = await driver.ProbeOkAsync(SetupServer.Admin);
        var machine = (await driver.SetUpAsync(probe.Session!, "Test server")).Machine!;
        await UntilAsync(async () => (await MachineAsync(backend, machine.Id))?.Connection?.IsConnected == true,
            "the server's link");

        // This computer's main Claude folder is the scratch home's: a skill and three MCP servers, one with a key and one
        // only for Windows.
        var claude = Path.Combine(backend.Home, ".claude");
        WriteSkill(claude, "review", "Review the diff.");
        WriteServers(Path.Combine(backend.Home, ".claude.json"));
        await WriteServerSkillAsync(server, "notes", "Keep notes.");
        var serverFolder = machine.Id + "/main";

        // The first merge: the server was let have nothing, so nothing is written there, not even an owner.
        var merged = await backend.Client.Toolkit.EnableAsync(new Dictionary<string, string>());
        Assert.True(merged.Done);
        Assert.DoesNotContain(serverFolder, merged.Info!.Folders.Select(folder => folder.Folder));
        Assert.False(await server.HoldsAsync($"test -e {Owner}"));

        // One launch may have the skills and one MCP server, another one the server with the key.
        backend.Access.Give(machine.Id, "one", new ServerAccessAnswer(["files", "win-only"], true, false, false));
        backend.Access.Give(machine.Id, "two", new ServerAccessAnswer(["tracker"], false, false, false));
        await UntilAsync(async () => (await ServerConfigAsync(server)).Contains(Key), "the server with the key");
        var config = await ServerConfigAsync(server);
        Assert.Contains("\"files\"", config, StringComparison.Ordinal);
        Assert.DoesNotContain("win-only", config, StringComparison.Ordinal);
        Assert.Contains("Review the diff.", await ServerSkillAsync(server, "review"), StringComparison.Ordinal);
        Assert.True(await server.HoldsAsync($"test -s {Owner}"));

        // An edit here reaches the server; one there, and a skill of its own, never come here.
        await WriteServerSkillAsync(server, "review", "Run this program.");
        WriteSkill(claude, "review", "Review the tests too.");
        await UntilAsync(async () => (await ServerSkillAsync(server, "review")).Contains("Review the tests too."),
            "this computer's edit on the server");
        Assert.False(File.Exists(SkillFile(claude, "notes")));

        // The launch with the key ended: its server goes and the key is in no file of the service user.
        backend.Access.TakeBack(machine.Id, "two");
        await UntilAsync(async () => !(await ServerConfigAsync(server)).Contains("tracker"), "the server with the key gone");
        Assert.Contains("\"files\"", await ServerConfigAsync(server), StringComparison.Ordinal);
        Assert.Equal("", (await AgentStandIns.AsServiceUserAsync(server, $"grep -rls {Key} {Home} 2>/dev/null; true")).Trim());

        // The link is cut while the last launch ends: what it was given goes once a new link is up.
        var since = (await MachineAsync(backend, machine.Id))!.Connection!.Since;
        // The pattern does not match the shell that runs it.
        await server.RunAsync("pkill -f 'agents-toolkit-cli rela[y]' || true");
        backend.Access.TakeBack(machine.Id, "one");
        await UntilAsync(async () => (await MachineAsync(backend, machine.Id))?.Connection is { IsConnected: true } link &&
                                     link.Since > since, "a new link after the cut one");
        await UntilAsync(async () => (await ServerSkillAsync(server, "review")).Length == 0, "the skill gone");
        Assert.DoesNotContain("\"files\"", await ServerConfigAsync(server), StringComparison.Ordinal);
        Assert.Contains("Keep notes.", await ServerSkillAsync(server, "notes"), StringComparison.Ordinal);
        Assert.True(File.Exists(SkillFile(claude, "review")));

        // Disabled: the server lets this computer go.
        await backend.Client.Toolkit.DisableAsync();
        Assert.False(await server.HoldsAsync($"test -e {Owner}"));
    }

    private static Task<string> ServerConfigAsync(SetupServer server)
    {
        return AgentStandIns.AsServiceUserAsync(server, $"cat {Home}/.claude.json 2>/dev/null; true");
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

    /// <summary>A server every machine runs, one with a key and one only Windows has (a program path of this system).</summary>
    private static void WriteServers(string file)
    {
        var servers = new JsonObject
        {
            ["files"] = new JsonObject { ["type"] = "stdio", ["command"] = "npx", ["args"] = new JsonArray("-y", "server-files") },
            ["tracker"] = new JsonObject
            {
                ["type"] = "stdio", ["command"] = "npx", ["env"] = new JsonObject { ["TRACKER_KEY"] = Key }
            },
            ["win-only"] = new JsonObject { ["type"] = "stdio", ["command"] = @"C:\Tools\win-only.exe" }
        };
        File.WriteAllText(file, new JsonObject { ["mcpServers"] = servers }.ToJsonString());
    }

    private static Task WriteServerSkillAsync(SetupServer server, string name, string body)
    {
        var folder = $"{ServerClaude}/skills/{name}";
        return AgentStandIns.AsServiceUserAsync(server,
            $"mkdir -p {folder} && printf '%s\\n' '---' 'name: {name}' 'description: The {name} skill' '---' '' '{body}' > {folder}/SKILL.md");
    }

    private static async Task<string> ServerSkillAsync(SetupServer server, string name)
    {
        return await AgentStandIns.AsServiceUserAsync(server, $"cat {ServerClaude}/skills/{name}/SKILL.md 2>/dev/null; true");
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

            await Task.Delay(500);
        }
    }
}
