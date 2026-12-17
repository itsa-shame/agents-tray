using System.Diagnostics;
using System.Text.Json.Nodes;
using AgentsTray.Cli.Tests;
using Xunit.Abstractions;

namespace AgentsTray.Remote.IntegrationTests;

/// <summary>
///     Stage K5's done-when (docs/shared-toolkit/PLAN.md) through the local backend's API, against a server set up by the
///     setup flow: the first merge's preview writes nothing there, the merge brings the server's main Claude folder into
///     the toolkit both ways (a Windows-only MCP server stays here), an edit there reaches this computer at the next poll
///     and one here reaches the server at once, a change made there while the link is down arrives once it is back,
///     and disabling lets the server go while its folder keeps what it holds.
/// </summary>
[Trait("Needs", "Docker")]
public sealed class RemoteToolkitTests(ServerPackage package, ITestOutputHelper output) : IClassFixture<ServerPackage>
{
    private const string Home = AgentStandIns.Home;
    private const string ServerClaude = Home + "/.claude";
    private const string Owner = Home + "/.local/share/AgentsTray/toolkit/owner";

    /// <summary>A server's folders are read every minute while it is linked, and at once when its link comes up.</summary>
    private static readonly TimeSpan Wait = TimeSpan.FromMinutes(4);

    [Fact]
    public async Task A_server_s_folder_follows_this_computer_s_toolkit_both_ways_and_catches_up_after_a_cut_link()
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

        // This computer's main Claude folder is the scratch home's: a skill and two MCP servers, one only for Windows.
        var claude = Path.Combine(backend.Home, ".claude");
        WriteSkill(claude, "review", "Review the diff.");
        WriteServers(Path.Combine(backend.Home, ".claude.json"));
        await WriteServerSkillAsync(server, "notes", "Keep notes.");
        var serverFolder = machine.Id + "/main";

        // The preview names the server's folder and writes nothing there: no owner, the server's switch off.
        var preview = await backend.Client.Toolkit.MergePreviewAsync(null, null, null);
        output.WriteLine("preview: " + string.Join("; ", preview.Changes.Select(folder =>
            folder.Folder + ": " + string.Join(", ", folder.Changes.Select(change => $"{change.Change} {change.Kind}/{change.Name}" +
                (change.NotHere is { } why ? $" ({why})" : ""))))));
        Assert.Empty(preview.Conflicts);
        Assert.Contains(preview.Changes, folder => folder.Folder == serverFolder);
        Assert.False(await server.HoldsAsync($"test -e {Owner}"));

        var merged = await backend.Client.Toolkit.EnableAsync(new Dictionary<string, string>());
        Assert.True(merged.Done);
        Assert.Contains(serverFolder, merged.Info!.Folders.Select(folder => folder.Folder));
        Assert.True(await server.HoldsAsync($"test -s {Owner}"));
        Assert.Contains("Review the diff.", await ServerSkillAsync(server, "review"), StringComparison.Ordinal);
        Assert.Contains("Keep notes.", await File.ReadAllTextAsync(SkillFile(claude, "notes")), StringComparison.Ordinal);
        var serverConfig = await AgentStandIns.AsServiceUserAsync(server, $"cat {Home}/.claude.json");
        Assert.Contains("\"files\"", serverConfig, StringComparison.Ordinal);
        Assert.DoesNotContain("win-only", serverConfig, StringComparison.Ordinal);

        // An edit on the server reaches this computer at the next poll; one here reaches the server at once.
        var watch = Stopwatch.StartNew();
        await WriteServerSkillAsync(server, "notes", "Keep short notes.");
        await UntilAsync(async () => (await File.ReadAllTextAsync(SkillFile(claude, "notes"))).Contains("Keep short notes."),
            "the server's edit here");
        output.WriteLine($"the server's edit came in {watch.Elapsed.TotalSeconds:0} s");
        WriteSkill(claude, "review", "Review the tests too.");
        await UntilAsync(async () => (await ServerSkillAsync(server, "review")).Contains("Review the tests too."),
            "this computer's edit on the server");

        // The link is cut; a skill made there meanwhile arrives once a new link is up.
        var since = (await MachineAsync(backend, machine.Id))!.Connection!.Since;
        // The pattern does not match the shell that runs it.
        await server.RunAsync("pkill -f 'agents-tray-cli rela[y]' || true");
        await WriteServerSkillAsync(server, "late", "Made while the link was down.");
        await UntilAsync(async () => (await MachineAsync(backend, machine.Id))?.Connection is { IsConnected: true } link &&
                                     link.Since > since, "a new link after the cut one");
        await UntilAsync(() => Task.FromResult(File.Exists(SkillFile(claude, "late"))), "the skill made while the link was down");

        // Disabled: the server lets this computer go and keeps what its folder holds.
        await backend.Client.Toolkit.DisableAsync();
        Assert.False(await server.HoldsAsync($"test -e {Owner}"));
        Assert.Contains("Review the tests too.", await ServerSkillAsync(server, "review"), StringComparison.Ordinal);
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

    private static async Task<AgentsTray.Domain.Config.Machines.Machine?> MachineAsync(TestBackend backend, string machineId)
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
