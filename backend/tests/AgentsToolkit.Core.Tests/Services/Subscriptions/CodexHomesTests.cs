using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Subscriptions.Folders;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Tests.Services.Subscriptions;

public class CodexHomesTests
{

    private static readonly TrayCli Cli = new(HostOs.Windows, "agents-toolkit-cli");
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void Lists_the_main_folder_first_then_one_folder_per_codex_subscription()
    {
        var app = new AppPaths(Path.Combine("C:", "data"));
        var main = new CodexPaths(Path.Combine("C:", "home", ".codex"));
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Codex, "Work", Now).Value!;

        var homes = SubscriptionFolders.For(state, AgentKind.Codex, main.Home, app);

        Assert.Equal(["codex", "work"], homes.Select(h => h.AccountId));
        Assert.Equal(main.Home, homes[0].Path);
        Assert.Equal(Path.Combine("C:", "data", "codex", "work"), homes[1].Path);
    }

    [Fact]
    public void A_codex_folder_needs_a_valid_account_id()
    {
        var app = new AppPaths("data");

        Assert.Throws<ArgumentException>(() => app.CodexHomeFor("../x"));
        Assert.Throws<ArgumentException>(() => app.CodexHomeFor(AccountsState.CodexMainId));
    }

    [Fact]
    public void Offers_only_what_the_main_folder_has()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine(".codex", "config.toml"), "model = \"x\"");
        dir.Write(Path.Combine(".codex", "skills", "review", "SKILL.md"), "skill");

        var available = new CodexSubscriptions(new CodexPaths(dir.Combine(".codex"))).SeedChoices();

        Assert.Equal([CodexSubscriptions.Config, CodexSubscriptions.Skills], available);
    }

    [Fact]
    public void Copies_the_chosen_items_without_overwriting_and_without_codex_system_skills()
    {
        using var dir = new TempDir();
        var main = new CodexPaths(dir.Combine(".codex"));
        dir.Write(Path.Combine(".codex", "config.toml"), "model = \"main\"");
        dir.Write(Path.Combine(".codex", "AGENTS.md"), "rules");
        dir.Write(Path.Combine(".codex", "skills", "review", "SKILL.md"), "skill");
        dir.Write(Path.Combine(".codex", "skills", ".system", "builtin", "SKILL.md"), "codex's own");
        dir.Write(Path.Combine(".codex", "prompts", "fix.md"), "prompt");
        var home = dir.Combine("data", "codex", "work");
        dir.Write(Path.Combine("data", "codex", "work", "AGENTS.md"), "kept");

        var copied = new CodexSubscriptions(main).Seed(home,
            [CodexSubscriptions.Config, CodexSubscriptions.Instructions, CodexSubscriptions.Skills], Cli);

        Assert.Equal([CodexSubscriptions.Config, CodexSubscriptions.Skills], copied);
        Assert.Equal("model = \"main\"", File.ReadAllText(Path.Combine(home, "config.toml")));
        Assert.Equal("kept", File.ReadAllText(Path.Combine(home, "AGENTS.md")));
        Assert.True(File.Exists(Path.Combine(home, "skills", "review", "SKILL.md")));
        Assert.False(Directory.Exists(Path.Combine(home, "skills", ".system")));
        Assert.False(Directory.Exists(Path.Combine(home, "prompts")));
    }

    [Fact]
    public void Creates_an_empty_folder_when_nothing_is_chosen()
    {
        using var dir = new TempDir();
        var home = dir.Combine("data", "codex", "work");

        var copied = new CodexSubscriptions(new CodexPaths(dir.Combine("missing"))).Seed(home, [CodexSubscriptions.Config],
            Cli);

        Assert.Empty(copied);
        Assert.True(Directory.Exists(home));
    }

    [Fact]
    public void Deletes_only_a_subscription_folder_in_the_data_folder()
    {
        using var dir = new TempDir();
        var app = new AppPaths(dir.Combine("data"));
        dir.Write(Path.Combine("data", "codex", "work", "sessions", "x.jsonl"), "{}");
        dir.Write(Path.Combine("data", "codex", "other", "auth.json"), "{}");

        FolderSeed.DeleteFolderOf(app, AgentKind.Codex, "work");

        Assert.False(Directory.Exists(app.CodexHomeFor("work")));
        Assert.True(Directory.Exists(app.CodexHomeFor("other")));
        FolderSeed.DeleteFolderOf(app, AgentKind.Codex, "gone");
        Assert.Throws<ArgumentException>(() => FolderSeed.DeleteFolderOf(app, AgentKind.Codex, AccountsState.CodexMainId));
    }
}