using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Core.Services.Memory;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Core.Tests.Services.Memory;

/// <summary>The folders of this computer's subscriptions brought to what the switches say, on scratch folders.</summary>
public sealed class MemoryConnectionsTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    private sealed record Scene(TempDir Temp, AppState State, MemoryFiles Files, MemoryConnections Connections)
    {
        public string Claude => Temp.Combine("home", ".claude");
        public string ClaudeJson => Temp.Combine("home", ".claude.json");
        public string Codex => Temp.Combine("home", ".codex");
        public string Agy => Temp.Combine("home", ".gemini");
    }

    /// <summary>The three agents' own folders in a scratch home, a second Codex subscription, and the store installed or not.</summary>
    private static Scene Make(TempDir temp, bool enabled, bool installed = true)
    {
        var home = temp.Combine("home");
        var paths = new AppPaths(temp.Combine("data"));
        var accounts = AccountsState.Initial(Now).AddWithFolder(AgentKind.Codex, "Work", Now).Value!;
        var state = new AppState(paths, AppConfig.Defaults(home) with { SharedMemory = enabled }, accounts,
            new UnsavedSettingsStore());
        var claude = new ClaudePaths(Path.Combine(home, ".claude")) { GlobalConfigFile = Path.Combine(home, ".claude.json") };
        var agents = AgentsService.For(AgentMachine.Current(), claude, new CodexPaths(Path.Combine(home, ".codex")),
            new AntigravityPaths(Path.Combine(home, ".gemini")));
        foreach (var folder in new[] { claude.ConfigDir, Path.Combine(home, ".codex"), paths.FolderFor(AgentKind.Codex, "work") })
            Directory.CreateDirectory(folder);

        var files = new MemoryFiles(paths.MemoryDir, MemoryRelease.For(HostOs.Linux, Architecture.X64)!);
        if (installed)
        {
            Directory.CreateDirectory(files.InstallDir);
            File.WriteAllText(files.Executable, "the store");
            File.WriteAllText(files.Marker, files.Archive.Sha256 + "\n");
        }

        return new Scene(temp, state, files,
            new MemoryConnections(state, agents, files, HostOs.Linux, NullLogger<MemoryConnections>.Instance));
    }

    [Fact]
    public void Enabled_and_installed_connects_every_folder_that_is_there_and_skips_an_agent_never_used()
    {
        using var temp = new TempDir();
        var scene = Make(temp, true);

        var results = scene.Connections.Reconcile();

        Assert.Equal([(AgentKind.Claude, "main"), (AgentKind.Codex, "codex"), (AgentKind.Codex, "work")],
            results.Select(result => (result.Agent, result.AccountId)));
        Assert.All(results, result => Assert.Equal(MemoryConnectionOutcome.Connected, result.Outcome));
        Assert.Contains("ai-memory", File.ReadAllText(scene.ClaudeJson));
        Assert.Contains(scene.Files.Executable, (string?)JsonNode.Parse(
            File.ReadAllText(Path.Combine(scene.Claude, "settings.json")))!["hooks"]!["Stop"]![0]!["hooks"]![0]!["command"]);
        Assert.Contains("[mcp_servers.ai-memory]", File.ReadAllText(Path.Combine(scene.Codex, "config.toml")));
        Assert.True(File.Exists(Path.Combine(scene.State.Paths.FolderFor(AgentKind.Codex, "work"), "hooks.json")));
        Assert.False(Directory.Exists(scene.Agy));
        Assert.All(scene.Connections.Reconcile(), result => Assert.Equal(MemoryConnectionOutcome.Unchanged, result.Outcome));
    }

    [Fact]
    public void A_subscription_switched_off_is_disconnected_and_the_others_stay()
    {
        using var temp = new TempDir();
        var scene = Make(temp, true);
        scene.Connections.Reconcile();

        scene.State.UpdateAccounts(scene.State.Accounts.SetSharedMemory("work", false).Value!);
        var results = scene.Connections.Reconcile();

        Assert.Equal(MemoryConnectionOutcome.Disconnected, results.Single(result => result.AccountId == "work").Outcome);
        Assert.Equal(MemoryConnectionOutcome.Unchanged, results.Single(result => result.AccountId == "codex").Outcome);
        Assert.DoesNotContain("ai-memory",
            File.ReadAllText(Path.Combine(scene.State.Paths.FolderFor(AgentKind.Codex, "work"), "config.toml")));
    }

    [Fact]
    public void Disabling_disconnects_everything_and_a_store_not_yet_installed_connects_nothing()
    {
        using var temp = new TempDir();
        var scene = Make(temp, true);
        scene.Connections.Reconcile();

        scene.State.UpdateConfig(scene.State.Config with { SharedMemory = false });
        Assert.All(scene.Connections.Reconcile(), result => Assert.Equal(MemoryConnectionOutcome.Disconnected, result.Outcome));
        Assert.Null(JsonNode.Parse(File.ReadAllText(scene.ClaudeJson))!["mcpServers"]!["ai-memory"]);

        using var other = new TempDir();
        var waiting = Make(other, true, false);
        Directory.CreateDirectory(waiting.Files.Root);
        Assert.All(waiting.Connections.Reconcile(), result => Assert.Equal(MemoryConnectionOutcome.Unchanged, result.Outcome));
        Assert.False(File.Exists(waiting.ClaudeJson));
    }

    [Fact]
    public void Never_enabled_touches_and_reads_nothing()
    {
        using var temp = new TempDir();
        var scene = Make(temp, false, false);
        File.WriteAllText(Path.Combine(scene.Claude, "settings.json"), "not json at all");

        Assert.Empty(scene.Connections.Reconcile());
    }

    [Fact]
    public void A_file_that_does_not_read_is_reported_and_the_other_folders_go_on()
    {
        using var temp = new TempDir();
        var scene = Make(temp, true);
        File.WriteAllText(Path.Combine(scene.Codex, "hooks.json"), "[ not an object ]");

        var results = scene.Connections.Reconcile();

        Assert.NotNull(results.Single(result => result.AccountId == "codex").Error);
        Assert.Equal(MemoryConnectionOutcome.Connected, results.Single(result => result.AccountId == "work").Outcome);
        Assert.Equal(MemoryConnectionOutcome.Connected, results.Single(result => result.AccountId == "main").Outcome);
    }

    [Fact]
    public async Task Watching_reconciles_when_a_switch_changes_and_not_for_other_settings()
    {
        using var temp = new TempDir();
        var scene = Make(temp, true);
        scene.Connections.Reconcile();
        scene.Connections.Watch();
        var work = Path.Combine(scene.State.Paths.FolderFor(AgentKind.Codex, "work"), "config.toml");
        var written = File.GetLastWriteTimeUtc(work);

        scene.State.UpdateConfig(scene.State.Config with { Language = Language.Ru });
        scene.State.UpdateAccounts(scene.State.Accounts.SetSharedMemory("work", false).Value!);

        for (var i = 0; i < 100 && File.ReadAllText(work).Contains("ai-memory"); i++) await Task.Delay(50);
        Assert.DoesNotContain("ai-memory", File.ReadAllText(work));
        Assert.Contains("ai-memory", File.ReadAllText(Path.Combine(scene.Codex, "config.toml")));
        Assert.True(File.GetLastWriteTimeUtc(work) >= written);
    }
}
