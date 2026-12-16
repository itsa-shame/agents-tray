using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Agents.Antigravity;
using AgentsTray.Core.Services.Agents.Claude;
using AgentsTray.Core.Services.Agents.Codex;
using AgentsTray.Core.Services.Agents.Models;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Core.Services.Subscriptions;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Transfer;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.Core.Tests.Services.Subscriptions;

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
        var service = new SubscriptionsService(agents, state, new TrayCli(HostOs.Windows, "agents-tray-cli"),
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

    [Fact]
    public async Task Skills_and_rules_go_from_claude_to_a_codex_subscription_with_a_backup_of_what_they_replace()
    {
        using var dir = new TempDir();
        var followed = new List<string>();
        var (service, state) = Make(dir, (agent, folder) => followed.Add($"{AgentKinds.Code(agent)} {folder}"));
        dir.Write(Path.Combine(".claude", "skills", "review", "SKILL.md"), "claude's review");
        dir.Write(Path.Combine(".claude", "rules", "style.md"), "Use tabs.\n");
        dir.Write(Path.Combine(".codex", "skills", "review", "SKILL.md"), "codex's review");
        dir.Write(Path.Combine(".codex", "skills", "own", "SKILL.md"), "codex's own");
        TransferKind[] kinds = [TransferKind.Skills, TransferKind.Rules];

        var preview = await service.TransferPreviewAsync(AccountsState.CodexMainId, AgentKind.Codex,
            [AccountsState.MainId], kinds);
        var report = await service.TransferAsync(AccountsState.CodexMainId, [AccountsState.MainId], kinds);

        Assert.Equal(
        [
            new TransferChange(TransferKind.Skills, "review", SyncChangeKind.Replaced, AccountsState.MainId),
            new TransferChange(TransferKind.Rules, "style", SyncChangeKind.Added, AccountsState.MainId)
        ], preview.Changes);
        Assert.Null(preview.BackupFolder);
        Assert.Equal(preview.Changes, report.Changes);
        Assert.Equal("claude's review", File.ReadAllText(dir.Combine(".codex", "skills", "review", "SKILL.md")));
        Assert.Equal("codex's own", File.ReadAllText(dir.Combine(".codex", "skills", "own", "SKILL.md")));
        Assert.Contains("Use tabs.", File.ReadAllText(dir.Combine(".codex", "AGENTS.md")));
        Assert.StartsWith(state.Paths.SyncBackupsDir, report.BackupFolder);
        Assert.EndsWith("-codex-codex", report.BackupFolder);
        Assert.Equal("codex's review",
            File.ReadAllText(Path.Combine(report.BackupFolder!, "skills", "review", "SKILL.md")));
        Assert.Equal([$"codex {dir.Combine(".codex")}"], followed);
    }

    [Fact]
    public async Task A_new_subscription_is_previewed_against_an_empty_folder()
    {
        using var dir = new TempDir();
        var (service, state) = Make(dir);
        dir.Write(Path.Combine(".claude", "skills", "review", "SKILL.md"), "claude's review");
        dir.Write(Path.Combine(".codex", "skills", "review", "SKILL.md"), "codex's review");

        var preview = await service.TransferPreviewAsync(null, AgentKind.Antigravity,
            [AccountsState.CodexMainId, AccountsState.MainId], [TransferKind.Skills]);

        Assert.Equal(
        [
            new TransferChange(TransferKind.Skills, "review", SyncChangeKind.Added, AccountsState.CodexMainId),
            new TransferChange(TransferKind.Skills, "review", SyncChangeKind.Added, AccountsState.MainId)
            {
                Skipped = true, Notes = [new TransferNote(TransferNoteKind.Shadowed, AccountsState.CodexMainId)]
            }
        ], preview.Changes);
        Assert.False(Directory.Exists(state.Paths.SyncBackupsDir));
    }

    [Fact]
    public async Task A_new_folder_takes_from_the_subscriptions_chosen_after_its_master_and_keeps_the_master_s()
    {
        using var dir = new TempDir();
        var (service, state) = Make(dir);
        dir.Write(Path.Combine(".codex", "skills", "review", "SKILL.md"), "the master's review");
        dir.Write(Path.Combine(".claude", "skills", "review", "SKILL.md"), "claude's review");
        dir.Write(Path.Combine(".claude", "skills", "plan", "SKILL.md"), "claude's plan");
        dir.Write(Path.Combine(".claude", "rules", "style.md"), "Use tabs.\n");
        dir.Write(Path.Combine(".claude", "CLAUDE.md"), "Not copied into a new folder.\n");
        dir.Write(".claude.json",
            """{ "mcpServers": { "docs": { "type": "http", "url": "https://mcp.example.com/mcp" }, "ai-memory": { "type": "stdio", "command": "ai-memory", "args": [], "env": {} } } }""");

        var added = await service.AddWithFolderAsync(AgentKind.Codex, "Team", [CodexSubscriptions.Skills],
            [AccountsState.MainId], false);

        Assert.True(added.IsOk);
        var team = state.Paths.FolderFor(AgentKind.Codex, "team");
        Assert.Equal("the master's review", File.ReadAllText(Path.Combine(team, "skills", "review", "SKILL.md")));
        Assert.Equal("claude's plan", File.ReadAllText(Path.Combine(team, "skills", "plan", "SKILL.md")));
        var instructions = File.ReadAllText(Path.Combine(team, "AGENTS.md"));
        Assert.Contains("Use tabs.", instructions);
        Assert.DoesNotContain("Not copied", instructions);
        var config = File.ReadAllText(Path.Combine(team, "config.toml"));
        Assert.Contains("[mcp_servers.docs]", config);
        Assert.DoesNotContain("ai-memory", config);
        Assert.False(service.Accounts.Find("team")!.SharedMemory);
        Assert.False(Directory.Exists(state.Paths.SyncBackupsDir));
    }

    [Fact]
    public async Task There_is_no_transfer_from_an_unknown_subscription_or_from_the_target_itself()
    {
        using var dir = new TempDir();
        var (service, _) = Make(dir);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.TransferAsync(AccountsState.CodexMainId, ["nobody"], [TransferKind.Skills]));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.TransferPreviewAsync(AccountsState.MainId, AgentKind.Claude, [AccountsState.MainId],
                [TransferKind.Skills]));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.AddWithFolderAsync(AgentKind.Codex, "Team", [], ["nobody"]));
        Assert.Null(service.Accounts.Find("team"));
    }
}