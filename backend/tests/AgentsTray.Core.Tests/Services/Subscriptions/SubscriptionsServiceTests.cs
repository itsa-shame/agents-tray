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
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.Core.Tests.Services.Subscriptions;

public class SubscriptionsServiceTests
{
    private const string Token = "sk-ant-oat01-abcdefghijklmnopqrstuvwxyz0123456789";
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    private static (SubscriptionsService Service, AppState State) Make(TempDir dir,
        Action<AgentKind, string>? afterCopy = null)
    {
        var state = new AppState(new AppPaths(dir.Combine("data")), AppConfig.Defaults(dir.Path),
            AccountsState.Initial(Now), new UnsavedSettingsStore());
        var agents = AgentsService.For(AgentMachine.Current(), ClaudePaths.Resolve(null, dir.Path),
            new CodexPaths(dir.Combine(".codex")), AntigravityPaths.For(dir.Path));
        var service = new SubscriptionsService(agents, state, () => new PrefixProtector(),
            new TrayCli(HostOs.Windows, "agents-tray-cli"), NullLogger<SubscriptionsService>.Instance, afterCopy);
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

    [Fact]
    public async Task A_claude_subscription_keeps_its_token_protected()
    {
        using var dir = new TempDir();
        var (service, _) = Make(dir);

        var added = await service.AddWithTokenAsync("Work", Token);
        var refused = await service.AddWithTokenAsync("Other", "not-a-token");

        Assert.True(added.IsOk);
        Assert.Equal("protected:" + Token, service.Accounts.Find("work")!.ProtectedToken);
        Assert.Equal(AccountError.TokenInvalid, refused.Error);
        Assert.Null(service.Accounts.Find("other"));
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
    public async Task There_is_no_sync_for_the_master_itself_or_a_token()
    {
        using var dir = new TempDir();
        var (service, _) = Make(dir);
        await service.AddWithTokenAsync("Work", Token);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.SyncPreviewAsync(AccountsState.MainId, SyncDirection.FromMaster, [ClaudeSubscriptions.Rules]));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.SyncAsync("work", SyncDirection.FromMaster, [ClaudeSubscriptions.Rules]));
        Assert.Equal(AccountError.MasterNeedsFolder, service.SetMaster("work").Error);
    }

    private sealed class PrefixProtector : ITokenProtector
    {
        public string Protect(string token)
        {
            return "protected:" + token;
        }

        public string Unprotect(string protectedToken)
        {
            return protectedToken["protected:".Length..];
        }
    }
}