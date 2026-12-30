using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Persistence.Repositories;
using AgentsToolkit.Persistence.Repositories.Accounts;
using AgentsToolkit.Persistence.Repositories.History;
using AgentsToolkit.Persistence.Repositories.Launch;
using AgentsToolkit.Persistence.Repositories.Machines;
using AgentsToolkit.Persistence.Repositories.Settings;
using AgentsToolkit.Persistence.Repositories.Tokens;
using AgentsToolkit.Persistence.Repositories.Versions;

namespace AgentsToolkit.Persistence.Tests.InMemory;

/// <summary>
///     A copy of the factory's committed items; <see cref="Commit" /> makes the copy the committed state, disposing
///     without a commit drops it.
/// </summary>
internal sealed class InMemoryUnitOfWork(InMemoryUnitOfWorkFactory factory) : IUnitOfWork
{
    public IGeneralSettingsRepository GeneralSettings => _generalSettings;

    public IHotkeyRepository Hotkeys => _hotkeys;

    public ITileLookRepository TileLooks => _tileLooks;

    public IHistoryFolderRepository HistoryFolders => _historyFolders;

    public IPinnedSessionRepository PinnedSessions => _pinnedSessions;

    public IAgentVersionRepository AgentVersions => _agentVersions;

    public ILaunchAgentRepository LaunchAgents => _launchAgents;

    public ILaunchConfigRepository LaunchConfigs => _launchConfigs;

    public ILaunchChoiceRepository LaunchChoices => _launchChoices;

    public ILaunchMethodRepository LaunchMethods => _launchMethods;

    public IAccountRepository Accounts => _accounts;

    public IDefaultAccountRepository DefaultAccounts => _defaultAccounts;

    public IMachineRepository Machines => _machines;

    public IFolderMappingRepository FolderMappings => _folderMappings;

    public IHiddenFolderRepository HiddenFolders => _hiddenFolders;

    public ITelemetryAllowanceRepository TelemetryAllowed => _telemetryAllowed;

    public IBrowserProfileRepository BrowserProfiles => _browserProfiles;

    public IAgentTokenRepository AgentTokens => _agentTokens;

    private readonly InMemoryGeneralSettingsRepository _generalSettings = new();
    private readonly InMemoryHotkeyRepository _hotkeys = new();
    private readonly InMemoryTileLookRepository _tileLooks = new();
    private readonly InMemoryHistoryFolderRepository _historyFolders = new();
    private readonly InMemoryPinnedSessionRepository _pinnedSessions = new();
    private readonly InMemoryAgentVersionRepository _agentVersions = new();
    private readonly InMemoryLaunchAgentRepository _launchAgents = new();
    private readonly InMemoryLaunchConfigRepository _launchConfigs = new();
    private readonly InMemoryLaunchChoiceRepository _launchChoices = new();
    private readonly InMemoryLaunchMethodRepository _launchMethods = new();
    private readonly InMemoryAccountRepository _accounts = new();
    private readonly InMemoryDefaultAccountRepository _defaultAccounts = new();
    private readonly InMemoryMachineRepository _machines = new();
    private readonly InMemoryFolderMappingRepository _folderMappings = new();
    private readonly InMemoryHiddenFolderRepository _hiddenFolders = new();
    private readonly InMemoryTelemetryAllowanceRepository _telemetryAllowed = new();
    private readonly InMemoryBrowserProfileRepository _browserProfiles = new();
    private readonly InMemoryAgentTokenRepository _agentTokens = new();

    public void Dispose()
    {
    }

    public void Commit()
    {
        factory.Publish(this);
    }

    /// <summary>Takes every repository's items from <paramref name="source" />.</summary>
    public void CopyFrom(InMemoryUnitOfWork source)
    {
        _generalSettings.CopyFrom(source._generalSettings);
        _hotkeys.CopyFrom(source._hotkeys);
        _tileLooks.CopyFrom(source._tileLooks);
        _historyFolders.CopyFrom(source._historyFolders);
        _pinnedSessions.CopyFrom(source._pinnedSessions);
        _agentVersions.CopyFrom(source._agentVersions);
        _launchAgents.CopyFrom(source._launchAgents);
        _launchConfigs.CopyFrom(source._launchConfigs);
        _launchChoices.CopyFrom(source._launchChoices);
        _launchMethods.CopyFrom(source._launchMethods);
        _accounts.CopyFrom(source._accounts);
        _defaultAccounts.CopyFrom(source._defaultAccounts);
        _machines.CopyFrom(source._machines);
        _folderMappings.CopyFrom(source._folderMappings);
        _hiddenFolders.CopyFrom(source._hiddenFolders);
        _telemetryAllowed.CopyFrom(source._telemetryAllowed);
        _browserProfiles.CopyFrom(source._browserProfiles);
        _agentTokens.CopyFrom(source._agentTokens);
    }
}
