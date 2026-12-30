using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Backend.Toolkit;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Settings;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Core.Services.Subscriptions;
using AgentsToolkit.Core.Services.Toolkit;
using AgentsToolkit.Core.Services.Toolkit.Files;
using AgentsToolkit.Core.Services.Toolkit.History;
using AgentsToolkit.Core.Services.Toolkit.Local;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Backend.Tests.Toolkit;

/// <summary>
///     The backend's toolkit host over scratch folders of Claude Code and Codex (docs/shared-toolkit/PLAN.md, K4), with
///     its history (docs/toolkit-history/PLAN.md).
/// </summary>
public sealed partial class ToolkitHostTests : IDisposable
{
    private const string Review = "---\nname: review\ndescription: Проверяет изменения\n---\n\nПрочитай дифф.\n";

    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    private readonly string _root = Path.Combine(Path.GetTempPath(), "att-kit-" + Guid.NewGuid().ToString("N")[..8]);
    private readonly ToolkitHost _host;
    private readonly ISettingsService _settings;
    private readonly SubscriptionsService _subscriptions;
    private readonly AppState _state;

    public ToolkitHostTests()
    {
        _state = new AppState(new AppPaths(Path.Combine(_root, "data")), AppConfig.Defaults(_root),
            AccountsState.Initial(Now), new UnsavedSettingsStore());
        var agents = AgentsService.For(AgentMachine.Current(), ClaudePaths.Resolve(null, _root),
            new CodexPaths(Path.Combine(_root, ".codex")), AntigravityPaths.For(_root));
        _settings = new SettingsService(_state, NullLogger<SettingsService>.Instance);
        _subscriptions = new SubscriptionsService(agents, _state, new TrayCli(HostOs.Windows, "agents-toolkit-cli"),
            NullLogger<SubscriptionsService>.Instance);
        var journal = new ToolkitJournal(_state.Paths.ToolkitHistoryDir, TimeProvider.System,
            folderId => ToolkitLabels.Of(_state, folderId));
        var sync = new ToolkitSync(new ToolkitFiles(_state.Paths.ToolkitDir), TimeProvider.System,
            NullLogger<ToolkitSync>.Instance, journal);
        _host = new ToolkitHost(_state, _settings, new ToolkitFolders(_state, agents, HostOs.Windows), sync,
            TimeProvider.System, NullLogger<ToolkitHost>.Instance);
    }

    public void Dispose()
    {
        _host.Dispose();
        try
        {
            Directory.Delete(_root, true);
        }
        catch (IOException)
        {
            // A watch let go a moment late; the OS temp cleanup will take the folder.
        }
    }

    [Fact]
    public async Task The_first_merge_is_previewed_enabled_with_its_choice_and_then_an_edit_reaches_the_other_folder()
    {
        Write(".claude/skills/review/SKILL.md", Review);
        Write(".claude/rules/style.md", "Пиши коротко.\n");
        Write(".codex/skills/review/SKILL.md", Review.Replace("дифф", "весь дифф", StringComparison.Ordinal));
        _host.Start();

        var preview = _host.Preview(null, null, null);
        var refused = await _host.EnableAsync(new Dictionary<string, string>());
        var conflict = Assert.Single(preview.Conflicts);
        var claude = conflict.Variants.Single(variant => variant.Folders.Contains("local/main")).Id;
        var enabled = await _host.EnableAsync(new Dictionary<string, string> { [conflict.Id] = claude });

        Assert.Equal("skills/review", conflict.Id);
        Assert.Equal(ToolkitKind.Skills, conflict.Kind);
        Assert.Contains(preview.Changes.Single(change => change.Folder == "local/codex").Changes,
            change => change is { Kind: ToolkitKind.Rules, Name: "style", Change: ToolkitChangeKind.Added });
        Assert.False(refused.Done);
        Assert.True(enabled.Done);
        Assert.True(_settings.Config.SharedToolkit);
        Assert.Equal(Review, Read(".codex/skills/review/SKILL.md"));
        Assert.Contains(new ToolkitCount(ToolkitKind.Rules, 1), _host.Info.Counts);

        Write(".claude/rules/style.md", "Пиши очень коротко.\n");
        await Until(() => Read(".codex/AGENTS.md").Contains("Пиши очень коротко.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_skill_about_the_tray_s_server_stays_with_the_subscription_that_has_the_token()
    {
        Write(".claude/skills/review/SKILL.md", Review);
        ToolsSkill.Apply(Path.Combine(_root, ".claude", "skills"), true);
        Directory.CreateDirectory(Path.Combine(_root, ".codex"));
        _host.Start();

        await _host.EnableAsync(new Dictionary<string, string>());

        Assert.True(File.Exists(Path.Combine(_root, ".codex", "skills", "review", "SKILL.md")));
        Assert.False(Directory.Exists(Path.Combine(_root, ".codex", "skills", ToolsSkill.Name)));
        Assert.True(File.Exists(Path.Combine(_root, ".claude", "skills", ToolsSkill.Name, "SKILL.md")));
    }

    [Fact]
    public async Task A_server_is_offered_each_mcp_server_with_a_mark_on_those_that_hold_a_key()
    {
        Write(".claude/rules/style.md", "Пиши коротко.\n");
        Write(".claude.json", """
                              { "mcpServers": {
                                "docs": { "command": "npx", "args": ["docs"] },
                                "tracker": { "command": "npx", "env": { "TRACKER": "s3cret" } },
                                "search": { "type": "http", "url": "https://search.example/mcp?api_key=s3cret" } } }
                              """);
        var access = new ServerAccess();
        access.Give("build", "a", new ServerAccessAnswer(["docs", "gone"], true, true, false));
        var desk = new ServerAccessDesk(access, _state, _host);
        Assert.Null(desk.Offer("build"));

        _host.Start();
        await _host.EnableAsync(new Dictionary<string, string>());
        var offer = desk.Offer("build")!;

        Assert.Equal([new OfferedServer("docs", false), new OfferedServer("search", true), new OfferedServer("tracker", true)],
            offer.Servers);
        Assert.Equal((1, false, false), (offer.Guides, offer.Memory, offer.AgentSessions));
        Assert.Equal(new ServerAccessAnswer(["docs"], true, false, false), offer.Last);
    }

    [Fact]
    public async Task Disabling_forgets_the_toolkit_and_every_folder_keeps_what_it_holds()
    {
        Write(".claude/rules/style.md", "Пиши коротко.\n");
        Directory.CreateDirectory(Path.Combine(_root, ".codex"));
        _host.Start();
        await _host.EnableAsync(new Dictionary<string, string>());

        var info = await _host.DisableAsync();

        Assert.False(info.Enabled);
        Assert.False(_settings.Config.SharedToolkit);
        Assert.False(Directory.Exists(_state.Paths.ToolkitDir));
        Assert.Contains("Пиши коротко.", Read(".codex/AGENTS.md"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_subscription_joins_once_its_conflicts_are_chosen_and_leaves_with_its_folder_as_it_is()
    {
        Write(".claude/skills/review/SKILL.md", Review);
        Directory.CreateDirectory(Path.Combine(_root, ".codex"));
        _host.Start();
        await _host.EnableAsync(new Dictionary<string, string>());
        await _subscriptions.AddWithFolderAsync(AgentKind.Claude, "Team", [], sharedToolkit: false);
        var team = Path.Combine("data", "claude", "team");
        Write($"{team}/skills/review/SKILL.md", "---\nname: review\ndescription: Своя\n---\n\nСвоё.\n");

        var refused = await Assert.ThrowsAsync<BackendException>(() => Connect("team", true, null));
        var conflict = Assert.Single(_host.Preview(null, "team", null).Conflicts);
        var keep = conflict.Variants.Single(variant => variant.Folders.Contains("toolkit")).Id;
        var joined = await Connect("team", true, new Dictionary<string, string> { [conflict.Id] = keep });
        var left = await Connect("team", false, null);

        Assert.Equal(BackendErrorCode.InvalidArgument, refused.Code);
        Assert.True(joined.IsOk);
        Assert.Equal(Review, Read($"{team}/skills/review/SKILL.md"));
        Assert.True(left.IsOk);
        Assert.False(_state.Accounts.Find("team")!.SharedToolkit);
        Assert.Equal(Review, Read($"{team}/skills/review/SKILL.md"));
    }

    private Task<AccountsChange> Connect(string id, bool connected, IReadOnlyDictionary<string, string>? choices)
    {
        return _host.SetConnectedAsync(null, id, connected, choices,
            flag => Task.FromResult(_subscriptions.SetSharedToolkit(id, flag)));
    }

    private void Write(string relativePath, string text)
    {
        var file = Path.Combine(_root, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    private string Read(string relativePath)
    {
        var file = Path.Combine(_root, relativePath.Replace('/', Path.DirectorySeparatorChar));
        return File.Exists(file) ? File.ReadAllText(file) : "";
    }

    private static async Task Until(Func<bool> done)
    {
        var deadline = DateTime.UtcNow + Limit;
        while (!done())
        {
            Assert.True(DateTime.UtcNow < deadline, "The change did not arrive in time.");
            await Task.Delay(200);
        }
    }
}
