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

    private static (SubscriptionsService Service, AppState State) Make(TempDir dir)
    {
        var state = new AppState(new AppPaths(dir.Combine("data")), AppConfig.Defaults(dir.Path),
            AccountsState.Initial(Now), new UnsavedSettingsStore());
        var agents = AgentsService.For(AgentMachine.Current(), new ClaudePaths(dir.Combine(".claude")),
            new CodexPaths(dir.Combine(".codex")), AntigravityPaths.For(dir.Path));
        var service = new SubscriptionsService(agents, state, () => new PrefixProtector(),
            new TrayCli(HostOs.Windows, "agents-tray-cli"), NullLogger<SubscriptionsService>.Instance);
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
    public void Claude_has_nothing_to_copy()
    {
        using var dir = new TempDir();
        var (service, _) = Make(dir);

        Assert.Empty(service.SeedChoices(AgentKind.Claude));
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