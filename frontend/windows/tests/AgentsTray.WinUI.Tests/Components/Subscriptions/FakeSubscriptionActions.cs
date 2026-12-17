using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config.Browsers;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Processes;
using AgentsTray.Domain.Transfer;
using AgentsTray.WinUI.Components.Settings.Models;
using AgentsTray.WinUI.Components.Subscriptions.Models;
using AgentsTray.WinUI.Components.Subscriptions.ViewModels;

namespace AgentsTray.WinUI.Tests.Components.Subscriptions;

/// <summary>The Add subscription window's calls recorded and answered from what a test sets.</summary>
internal sealed class FakeSubscriptionActions : IAddSubscriptionActions
{
    public string? AddError { get; set; }

    public IReadOnlyList<InstallMethod> Methods { get; set; } = [InstallMethod.Native, InstallMethod.Npm];

    public IReadOnlyList<SeedItem> Seeds { get; set; } =
        [new("codex-config", "config.toml", false), new("codex-skills", "skills", true)];

    public List<(string? Machine, AgentKind Agent, string Name, int Items)> Folders { get; } = [];

    /// <summary>The sources and the common memory's switch each added folder came with, in the order of <see cref="Folders" />.</summary>
    public List<(IReadOnlyList<string> Sources, bool SharedMemory)> FolderSources { get; } = [];

    /// <summary>The machine's subscriptions a new one can take from.</summary>
    public IReadOnlyList<SubscriptionSource> Sources { get; set; } =
    [
        new("main", "Main", AgentKind.Claude), new("codex", "Main", AgentKind.Codex),
        new("team", "Team", AgentKind.Codex)
    ];

    /// <summary>What a transfer's preview answers.</summary>
    public TransferAnswer Preview { get; set; } = new(new TransferReport([], null), null);

    /// <summary>The previews asked, in order.</summary>
    public List<(string? Machine, string? Id, AgentKind Agent, IReadOnlyList<string> Sources, List<TransferKind> Kinds)>
        Previews { get; } = [];

    public List<(string? Machine, AgentKind Agent)> SignIns { get; } = [];

    /// <summary>The main subscriptions renamed, in order; <see cref="RenameError" /> refuses them.</summary>
    public List<(string? Machine, AgentKind Agent, string Name)> Renames { get; } = [];

    public string? RenameError { get; set; }

    public List<(string? Machine, AgentKind Agent, InstallMethod Method)> Installs { get; } = [];

    /// <summary>The browsers listed: Chrome with its default profile and a Work one where Claude in Chrome is.</summary>
    public BrowserInventory Browsers { get; set; } = new(
    [
        new InstalledBrowser(BrowserKind.Chrome,
            [new BrowserProfileInfo("Default", "Personal", false), new BrowserProfileInfo("Profile 2", "Work", true)])
    ]);

    /// <summary>The profiles made, in order (browser, agent, subscription).</summary>
    public List<(BrowserKind Browser, AgentKind Agent, string Account)> Created { get; } = [];

    /// <summary>The profiles saved for a subscription just added (agent, its name, the profile).</summary>
    public List<(AgentKind Agent, string Name, BrowserProfile Profile)> BrowserProfiles { get; } = [];

    public Task<string?> RenameMainAsync(string? machineId, AgentKind agent, string name)
    {
        Renames.Add((machineId, agent, name));
        return Task.FromResult(RenameError);
    }

    public void SignIn(string? machineId, AgentKind agent)
    {
        SignIns.Add((machineId, agent));
    }

    public Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(string? machineId, AgentKind agent)
    {
        return Task.FromResult(Seeds);
    }

    public string MasterName(string? machineId, AgentKind agent)
    {
        return "Main";
    }

    public Task<string?> AddFolderAccountAsync(string? machineId, AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items, IReadOnlyList<string>? sources = null, bool sharedMemory = true)
    {
        Folders.Add((machineId, agent, name, items.Count));
        FolderSources.Add((sources ?? [], sharedMemory));
        return Task.FromResult(AddError);
    }

    public IReadOnlyList<SubscriptionSource> SubscriptionsOn(string? machineId)
    {
        return Sources;
    }

    public Task<TransferAnswer> TransferPreviewAsync(string? machineId, string? id, AgentKind agent,
        IReadOnlyList<string> sources, IReadOnlyCollection<TransferKind> kinds)
    {
        Previews.Add((machineId, id, agent, sources, kinds.ToList()));
        return Task.FromResult(Preview);
    }

    public Task<IReadOnlyList<InstallMethod>> InstallMethodsAsync(string? machineId, AgentKind agent)
    {
        return Task.FromResult(Methods);
    }

    public Task<SwitchPlan> PlanInstallAsync(string? machineId, AgentKind agent, InstallMethod method)
    {
        SwitchPlan plan = method == InstallMethod.Native
            ? new SwitchPlan.Run(new ProcessStartSpec("sh", ["-c", "install.sh"], ProcessStartSpec.NoEnvironment, null))
            : new SwitchPlan.Unsupported(SwitchBlock.ToolMissing, "npm");
        return Task.FromResult(plan);
    }

    public void InstallAgent(string? machineId, AgentKind agent, InstallMethod method)
    {
        Installs.Add((machineId, agent, method));
    }

    public Task<BrowserInventory> ListBrowsersAsync()
    {
        return Task.FromResult(Browsers);
    }

    public Task<BrowserProfile?> CreateBrowserProfileAsync(BrowserKind browser, AgentKind agent, string accountId)
    {
        Created.Add((browser, agent, accountId));
        return Task.FromResult<BrowserProfile?>(new BrowserProfile(browser, "AgentsTray-" + accountId));
    }

    public string? LocalAccountId(AgentKind agent, string name)
    {
        return name.ToLowerInvariant();
    }

    public void SetBrowserProfile(AgentKind agent, string name, BrowserProfile profile)
    {
        BrowserProfiles.Add((agent, name, profile));
    }
}
