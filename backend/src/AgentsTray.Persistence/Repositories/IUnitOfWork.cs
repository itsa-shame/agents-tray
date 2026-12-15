using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.Persistence.Repositories.Accounts;
using AgentsTray.Persistence.Repositories.History;
using AgentsTray.Persistence.Repositories.Launch;
using AgentsTray.Persistence.Repositories.Machines;
using AgentsTray.Persistence.Repositories.Settings;
using AgentsTray.Persistence.Repositories.Versions;

namespace AgentsTray.Persistence.Repositories;

/// <summary>
///     The repositories over one view of the store. Their writes are kept until <see cref="Commit" />, which applies
///     them all or none; disposing without a commit drops them. Whether a read sees the writes kept so far is not part
///     of the contract: read first, then write. Errors of the store come as <see cref="StorageException" />.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    IGeneralSettingsRepository GeneralSettings { get; }

    IHotkeyRepository Hotkeys { get; }

    ITileLookRepository TileLooks { get; }

    IHistoryFolderRepository HistoryFolders { get; }

    IPinnedSessionRepository PinnedSessions { get; }

    IAgentVersionRepository AgentVersions { get; }

    ILaunchAgentRepository LaunchAgents { get; }

    ILaunchConfigRepository LaunchConfigs { get; }

    ILaunchChoiceRepository LaunchChoices { get; }

    ILaunchMethodRepository LaunchMethods { get; }

    IAccountRepository Accounts { get; }

    IDefaultAccountRepository DefaultAccounts { get; }

    IMachineRepository Machines { get; }

    IFolderMappingRepository FolderMappings { get; }

    IHiddenFolderRepository HiddenFolders { get; }

    ITelemetryAllowanceRepository TelemetryAllowed { get; }

    IBrowserProfileRepository BrowserProfiles { get; }

    void Commit();
}
