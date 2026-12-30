using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Persistence.Repositories.Accounts;
using AgentsToolkit.Persistence.Repositories.History;
using AgentsToolkit.Persistence.Repositories.Launch;
using AgentsToolkit.Persistence.Repositories.Machines;
using AgentsToolkit.Persistence.Repositories.Settings;
using AgentsToolkit.Persistence.Repositories.Tokens;
using AgentsToolkit.Persistence.Repositories.Versions;

namespace AgentsToolkit.Persistence.Repositories;

/// <summary>
///     The repositories over one <see cref="AppDbContext" />: their writes are tracked by it and saved together by
///     <see cref="Commit" /> (one SQLite transaction).
/// </summary>
internal sealed class UnitOfWork : IUnitOfWork
{
    public IGeneralSettingsRepository GeneralSettings { get; }

    public IHotkeyRepository Hotkeys { get; }

    public ITileLookRepository TileLooks { get; }

    public IHistoryFolderRepository HistoryFolders { get; }

    public IPinnedSessionRepository PinnedSessions { get; }

    public IAgentVersionRepository AgentVersions { get; }

    public ILaunchAgentRepository LaunchAgents { get; }

    public ILaunchConfigRepository LaunchConfigs { get; }

    public ILaunchChoiceRepository LaunchChoices { get; }

    public ILaunchMethodRepository LaunchMethods { get; }

    public IAccountRepository Accounts { get; }

    public IDefaultAccountRepository DefaultAccounts { get; }

    public IMachineRepository Machines { get; }

    public IFolderMappingRepository FolderMappings { get; }

    public IHiddenFolderRepository HiddenFolders { get; }

    public ITelemetryAllowanceRepository TelemetryAllowed { get; }

    public IBrowserProfileRepository BrowserProfiles { get; }

    public IAgentTokenRepository AgentTokens { get; }

    private readonly AppDbContext _context;

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
        GeneralSettings = new GeneralSettingsRepository(context);
        Hotkeys = new HotkeyRepository(context);
        TileLooks = new TileLookRepository(context);
        HistoryFolders = new HistoryFolderRepository(context);
        PinnedSessions = new PinnedSessionRepository(context);
        AgentVersions = new AgentVersionRepository(context);
        LaunchAgents = new LaunchAgentRepository(context);
        LaunchConfigs = new LaunchConfigRepository(context);
        LaunchChoices = new LaunchChoiceRepository(context);
        LaunchMethods = new LaunchMethodRepository(context);
        Accounts = new AccountRepository(context);
        DefaultAccounts = new DefaultAccountRepository(context);
        Machines = new MachineRepository(context);
        FolderMappings = new FolderMappingRepository(context);
        HiddenFolders = new HiddenFolderRepository(context);
        TelemetryAllowed = new TelemetryAllowanceRepository(context);
        BrowserProfiles = new BrowserProfileRepository(context);
        AgentTokens = new AgentTokenRepository(context);
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    public void Commit()
    {
        StorageGuard.Run(() => _context.SaveChanges());
    }
}
