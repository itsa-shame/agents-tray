using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Components.Subscriptions.Models;
using AgentsToolkit.WinUI.Components.Subscriptions.ViewModels;

namespace AgentsToolkit.WinUI.Tests.Components.Subscriptions;

/// <summary>The Add subscription window's calls recorded and answered from what a test sets.</summary>
internal sealed class FakeSubscriptionActions : IAddSubscriptionActions
{
    public string? AddError { get; set; }

    public IReadOnlyList<InstallMethod> Methods { get; set; } = [InstallMethod.Native, InstallMethod.Npm];

    public IReadOnlyList<SeedItem> Seeds { get; set; } =
        [new("codex-config", "config.toml", false), new("codex-skills", "skills", true)];

    /// <summary>What the master offers while the toolkit is on and the new folder is to be connected.</summary>
    public IReadOnlyList<SeedItem> SeedsBesideToolkit { get; set; } = [new("codex-config", "config.toml", false)];

    /// <summary>The toolkit switch each seed list was asked with, in order.</summary>
    public List<bool> SeedAsks { get; } = [];

    public List<(string? Machine, AgentKind Agent, string Name, int Items)> Folders { get; } = [];

    /// <summary>The common memory's switch each added folder came with, in the order of <see cref="Folders" />.</summary>
    public List<bool> FolderMemory { get; } = [];

    /// <summary>The shared toolkit's switch each added folder came with, in the order of <see cref="Folders" />.</summary>
    public List<bool> FolderToolkit { get; } = [];

    /// <summary>The shared toolkit is on: the form shows its switch.</summary>
    public bool ToolkitEnabled { get; set; }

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

    public Task<IReadOnlyList<SeedItem>> SeedChoicesAsync(string? machineId, AgentKind agent,
        bool sharedToolkit = true)
    {
        SeedAsks.Add(sharedToolkit);
        return Task.FromResult(sharedToolkit && ToolkitEnabled ? SeedsBesideToolkit : Seeds);
    }

    public string MasterName(string? machineId, AgentKind agent)
    {
        return "Main";
    }

    public Task<string?> AddFolderAccountAsync(string? machineId, AgentKind agent, string name,
        IReadOnlyCollection<SeedItem> items, bool sharedMemory = true, bool sharedToolkit = true)
    {
        Folders.Add((machineId, agent, name, items.Count));
        FolderMemory.Add(sharedMemory);
        FolderToolkit.Add(sharedToolkit);
        return Task.FromResult(AddError);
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
        return Task.FromResult<BrowserProfile?>(new BrowserProfile(browser, "AgentsToolkit-" + accountId));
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
