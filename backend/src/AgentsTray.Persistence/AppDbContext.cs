using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;
using AgentsTray.Persistence.Configurations;
using AgentsTray.Persistence.Configurations.Accounts;
using AgentsTray.Persistence.Configurations.History;
using AgentsTray.Persistence.Configurations.Launch;
using AgentsTray.Persistence.Configurations.Machines;
using AgentsTray.Persistence.Configurations.Settings;
using AgentsTray.Persistence.Configurations.Versions;
using AgentsTray.Persistence.Entities.Accounts;
using AgentsTray.Persistence.Entities.History;
using AgentsTray.Persistence.Entities.Launch;
using AgentsTray.Persistence.Entities.Machines;
using AgentsTray.Persistence.Entities.Settings;
using AgentsTray.Persistence.Entities.Versions;
using Microsoft.EntityFrameworkCore;

namespace AgentsTray.Persistence;

/// <summary>
///     The tables of <see cref="AppDatabase" />. Only the repositories use it; the rest of the app sees the domain types.
///     The configurations are listed, not found by reflection, so nothing depends on what a trimmed build keeps.
/// </summary>
internal sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<GeneralSettingsEntity> GeneralSettings => Set<GeneralSettingsEntity>();

    public DbSet<HotkeyEntity> Hotkeys => Set<HotkeyEntity>();

    public DbSet<TileLookEntity> TileLooks => Set<TileLookEntity>();

    public DbSet<HistoryFolderEntity> HistoryFolders => Set<HistoryFolderEntity>();

    public DbSet<PinnedSessionEntity> PinnedSessions => Set<PinnedSessionEntity>();

    public DbSet<AgentVersionEntity> AgentVersions => Set<AgentVersionEntity>();

    public DbSet<LaunchAgentEntity> LaunchAgents => Set<LaunchAgentEntity>();

    public DbSet<LaunchConfigEntity> LaunchConfigs => Set<LaunchConfigEntity>();

    public DbSet<LaunchChoiceEntity> LaunchChoices => Set<LaunchChoiceEntity>();

    public DbSet<LaunchMethodEntity> LaunchMethods => Set<LaunchMethodEntity>();

    public DbSet<AccountEntity> Accounts => Set<AccountEntity>();

    public DbSet<DefaultAccountEntity> DefaultAccounts => Set<DefaultAccountEntity>();

    public DbSet<MachineEntity> Machines => Set<MachineEntity>();

    public DbSet<FolderMappingEntity> FolderMappings => Set<FolderMappingEntity>();

    public DbSet<HiddenFolderEntity> HiddenFolders => Set<HiddenFolderEntity>();

    public DbSet<TelemetryAllowanceEntity> TelemetryAllowed => Set<TelemetryAllowanceEntity>();

    public DbSet<BrowserProfileEntity> BrowserProfiles => Set<BrowserProfileEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder
            .ApplyConfiguration(new GeneralSettingsEntityConfiguration())
            .ApplyConfiguration(new HotkeyEntityConfiguration())
            .ApplyConfiguration(new TileLookEntityConfiguration())
            .ApplyConfiguration(new HistoryFolderEntityConfiguration())
            .ApplyConfiguration(new PinnedSessionEntityConfiguration())
            .ApplyConfiguration(new AgentVersionEntityConfiguration())
            .ApplyConfiguration(new LaunchAgentEntityConfiguration())
            .ApplyConfiguration(new LaunchConfigEntityConfiguration())
            .ApplyConfiguration(new LaunchChoiceEntityConfiguration())
            .ApplyConfiguration(new LaunchMethodEntityConfiguration())
            .ApplyConfiguration(new AccountEntityConfiguration())
            .ApplyConfiguration(new DefaultAccountEntityConfiguration())
            .ApplyConfiguration(new MachineEntityConfiguration())
            .ApplyConfiguration(new FolderMappingEntityConfiguration())
            .ApplyConfiguration(new HiddenFolderEntityConfiguration())
            .ApplyConfiguration(new TelemetryAllowanceEntityConfiguration())
            .ApplyConfiguration(new BrowserProfileEntityConfiguration());
        SnakeCaseNames.Apply(modelBuilder.Model);
    }
}
