using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Core.Services.Subscriptions;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Tokens;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Core.Tests.Services.Subscriptions;

public class SubscriptionsServiceTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    private static (SubscriptionsService Service, AppState State) Make(TempDir dir,
        Action<AgentKind, string>? afterCopy = null)
    {
        var state = new AppState(new AppPaths(dir.Combine("data")), AppConfig.Defaults(dir.Path),
            AccountsState.Initial(Now), new UnsavedSettingsStore());
        var agents = AgentsService.For(AgentMachine.Current(), ClaudePaths.Resolve(null, dir.Path),
            new CodexPaths(dir.Combine(".codex")), AntigravityPaths.For(dir.Path));
        var service = new SubscriptionsService(agents, state, new TrayCli(HostOs.Windows, "agents-toolkit-cli"),
            NullLogger<SubscriptionsService>.Instance, afterCopy);
        return (service, state);
    }

    [Fact]
    public void A_change_is_saved_and_published_and_a_refused_one_changes_nothing()
    {
        using var dir = new TempDir();
        var (service, state) = Make(dir);
        var changes = 0;
        state.Changed += (_, _) => changes++;

        var refused = service.Rename(AccountsState.MainId, " ");
        var renamed = service.Rename(AccountsState.MainId, "Personal");

        Assert.Equal(AccountError.NameRequired, refused.Error);
        Assert.True(renamed.IsOk);
        Assert.Equal("Personal", service.Accounts.Find(AccountsState.MainId)!.Name);
        Assert.Equal(1, changes);
    }

    /// <summary>A Claude subscription that was a setup token before schema 8 has no folder yet.</summary>
    [Fact]
    public void A_subscription_without_its_folder_gets_one_with_the_status_line_and_the_freeze()
    {
        using var dir = new TempDir();
        var copied = new List<(AgentKind Agent, string Folder)>();
        var (service, state) = Make(dir, (agent, folder) => copied.Add((agent, folder)));
        state.UpdateAccounts(state.Accounts.AddWithFolder(AgentKind.Claude, "Work", Now).Value!
            .AddWithFolder(AgentKind.Codex, "Team", Now).Value!);
        var team = state.Paths.FolderFor(AgentKind.Codex, "team");
        Directory.CreateDirectory(team);

        service.PrepareMissingFolders();

        var work = state.Paths.FolderFor(AgentKind.Claude, "work");
        Assert.Contains("statusLine", File.ReadAllText(Path.Combine(work, "settings.json")));
        Assert.Equal([(AgentKind.Claude, work)], copied);
        Assert.Empty(Directory.EnumerateFileSystemEntries(team));
    }

    [Fact]
    public async Task A_codex_subscription_gets_its_folder_with_the_chosen_items_and_loses_it_on_request()
    {
        using var dir = new TempDir();
        var (service, state) = Make(dir);
        dir.Write(Path.Combine(".codex", "config.toml"), "model = \"gpt-5-codex\"");
        dir.Write(Path.Combine(".codex", "AGENTS.md"), "Be brief.");

        var choices = service.SeedChoices(AgentKind.Codex);
        var added = await service.AddWithFolderAsync(AgentKind.Codex, "Work", [CodexSubscriptions.Config]);
        var folder = state.Paths.FolderFor(AgentKind.Codex, "work");

        Assert.Equal([CodexSubscriptions.Config, CodexSubscriptions.Instructions], choices);
        Assert.True(added.IsOk);
        Assert.Equal("work", added.Value!.Accounts[^1].Id);
        Assert.True(File.Exists(Path.Combine(folder, "config.toml")));
        Assert.False(File.Exists(Path.Combine(folder, "AGENTS.md")));
        Assert.Equal([AccountsState.CodexMainId, "work"], service.FoldersOf(AgentKind.Codex).Select(folder => folder.AccountId));

        service.Remove("work");
        await service.DeleteFolderAsync(AgentKind.Codex, "work");

        Assert.Null(service.Accounts.Find("work"));
        Assert.False(Directory.Exists(folder));
    }

    [Fact]
    public async Task A_folder_that_cannot_be_made_adds_no_subscription()
    {
        using var dir = new TempDir();
        var (service, state) = Make(dir);
        var before = state.Accounts;
        dir.Write(Path.Combine("data", "agy", "second"), "a file where the folder goes");

        await Assert.ThrowsAnyAsync<IOException>(() =>
            service.AddWithFolderAsync(AgentKind.Antigravity, "Second", [AgySubscriptions.Settings]));

        Assert.Null(service.Accounts.Find("second"));
        Assert.Same(before, state.Accounts);
    }

    [Fact]
    public async Task A_removed_subscription_leaves_its_token_so_a_new_one_of_its_id_does_not_find_it()
    {
        using var dir = new TempDir();
        var (service, state) = Make(dir);
        await service.AddWithFolderAsync(AgentKind.Codex, "Team", []);
        state.UpdateConfig(state.Config with
        {
            AgentTokens = new AgentTokens([new AgentToken("t1", "Work", new AgentSessions(true, false), ["codex", "team"])])
        });

        service.Remove("team");

        Assert.Equal(["codex"], state.Config.AgentTokens.Items[0].Subscriptions);
    }

    [Fact]
    public void Claude_offers_what_its_master_has()
    {
        using var dir = new TempDir();
        var (service, _) = Make(dir);
        dir.Write(Path.Combine(".claude", "CLAUDE.md"), "be brief");

        Assert.Equal([ClaudeSubscriptions.Instructions], service.SeedChoices(AgentKind.Claude));
    }

    [Fact]
    public async Task A_new_folder_copies_from_the_master_and_follows_the_freeze()
    {
        using var dir = new TempDir();
        var followed = new List<string>();
        var (service, _) = Make(dir, (agent, folder) => followed.Add($"{AgentKinds.Code(agent)} {folder}"));
        dir.Write(Path.Combine(".claude", "CLAUDE.md"), "main's");
        await service.AddWithFolderAsync(AgentKind.Claude, "Team", [ClaudeSubscriptions.Instructions]);
        var team = dir.Combine("data", "claude", "team");
        File.WriteAllText(Path.Combine(team, "CLAUDE.md"), "team's");
        Assert.True(service.SetMaster("team").IsOk);

        await service.AddWithFolderAsync(AgentKind.Claude, "Work", [ClaudeSubscriptions.Instructions]);

        Assert.Equal("team's", File.ReadAllText(dir.Combine("data", "claude", "work", "CLAUDE.md")));
        Assert.Equal([$"claude {team}", $"claude {dir.Combine("data", "claude", "work")}"], followed);
        Assert.True(service.Accounts.Find("team")!.IsMaster);
    }

    [Fact]
    public async Task Beside_an_enabled_toolkit_a_sync_leaves_its_kinds_and_codex_keeps_its_servers_and_rules_block()
    {
        using var dir = new TempDir();
        var (service, state) = Make(dir);
        state.UpdateConfig(state.Config with { SharedToolkit = true });
        await service.AddWithFolderAsync(AgentKind.Codex, "Team", []);
        var team = dir.Combine("data", "codex", "team");
        dir.Write(Path.Combine(".codex", "config.toml"), "model = \"gpt-5.5\"\n\n[mcp_servers.master]\ncommand = \"m\"\n");
        dir.Write(Path.Combine(".codex", "AGENTS.md"), "Главные инструкции.\n");
        dir.Write(Path.Combine(".codex", "skills", "review", "SKILL.md"), "the master's review");
        dir.Write(Path.Combine("data", "codex", "team", "config.toml"), "model = \"o3\"\n\n[mcp_servers.team]\ncommand = \"t\"\n");
        dir.Write(Path.Combine("data", "codex", "team", "AGENTS.md"),
            "Свои.\n\n<!-- rules block: begin -->\n## Rules\n<!-- rules block: end -->\n");

        var offered = (await service.SyncPreviewAsync("team", SyncDirection.FromMaster, null)).Items;
        await service.SyncAsync("team", SyncDirection.FromMaster, null);

        Assert.DoesNotContain(CodexSubscriptions.Skills, offered);
        Assert.Equal("model = \"gpt-5.5\"\n\n[mcp_servers.team]\ncommand = \"t\"\n",
            File.ReadAllText(Path.Combine(team, "config.toml")));
        Assert.Equal("Главные инструкции.\n\n<!-- rules block: begin -->\n## Rules\n<!-- rules block: end -->\n",
            File.ReadAllText(Path.Combine(team, "AGENTS.md")));
        Assert.False(Directory.Exists(Path.Combine(team, "skills", "review")));
    }

    [Fact]
    public async Task A_new_subscription_connected_to_an_enabled_toolkit_takes_none_of_its_kinds_from_the_master()
    {
        using var dir = new TempDir();
        var (service, state) = Make(dir);
        state.UpdateConfig(state.Config with { SharedToolkit = true });
        dir.Write(Path.Combine(".claude", "rules", "a.md"), "main a");
        dir.Write(Path.Combine(".claude", "CLAUDE.md"), "Be brief.\n");

        var offered = service.SeedChoices(AgentKind.Claude);
        await service.AddWithFolderAsync(AgentKind.Claude, "Team", [ClaudeSubscriptions.Rules, ClaudeSubscriptions.Instructions]);
        await service.AddWithFolderAsync(AgentKind.Claude, "Solo", [ClaudeSubscriptions.Rules], sharedToolkit: false);

        Assert.Equal([ClaudeSubscriptions.Instructions], offered);
        Assert.False(File.Exists(dir.Combine("data", "claude", "team", "rules", "a.md")));
        Assert.True(File.Exists(dir.Combine("data", "claude", "team", "CLAUDE.md")));
        Assert.True(service.Accounts.Find("team")!.SharedToolkit);
        Assert.True(File.Exists(dir.Combine("data", "claude", "solo", "rules", "a.md")));
        Assert.False(service.Accounts.Find("solo")!.SharedToolkit);
    }

    [Fact]
    public async Task A_sync_takes_from_or_gives_to_the_master_with_a_backup()
    {
        using var dir = new TempDir();
        var (service, state) = Make(dir);
        dir.Write(Path.Combine(".claude", "rules", "a.md"), "main a");
        await service.AddWithFolderAsync(AgentKind.Claude, "Team", []);
        var team = dir.Combine("data", "claude", "team");
        dir.Write(Path.Combine("data", "claude", "team", "rules", "b.md"), "team b");

        var preview = await service.SyncPreviewAsync("team", SyncDirection.FromMaster, [ClaudeSubscriptions.Rules]);
        var taken = await service.SyncAsync("team", SyncDirection.FromMaster, [ClaudeSubscriptions.Rules]);

        Assert.Equal(preview.Changes, taken.Changes);
        Assert.Null(preview.BackupFolder);
        Assert.Equal(["rules/a.md", "rules/b.md"], taken.Changes.Select(change => change.Path));
        Assert.True(File.Exists(Path.Combine(team, "rules", "a.md")));
        Assert.False(File.Exists(Path.Combine(team, "rules", "b.md")));
        Assert.StartsWith(state.Paths.SyncBackupsDir, taken.BackupFolder);
        Assert.EndsWith("-claude-team", taken.BackupFolder);
        Assert.Equal("team b", File.ReadAllText(Path.Combine(taken.BackupFolder!, "rules", "b.md")));

        File.WriteAllText(Path.Combine(team, "rules", "a.md"), "team a");
        var given = await service.SyncAsync("team", SyncDirection.ToMaster, [ClaudeSubscriptions.Rules]);

        Assert.Equal("team a", File.ReadAllText(dir.Combine(".claude", "rules", "a.md")));
        Assert.EndsWith("-claude-main", given.BackupFolder);
    }

    [Fact]
    public async Task There_is_no_sync_for_the_master_itself_or_an_unknown_subscription()
    {
        using var dir = new TempDir();
        var (service, _) = Make(dir);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.SyncPreviewAsync(AccountsState.MainId, SyncDirection.FromMaster, [ClaudeSubscriptions.Rules]));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.SyncAsync("nobody", SyncDirection.FromMaster, [ClaudeSubscriptions.Rules]));
    }
}