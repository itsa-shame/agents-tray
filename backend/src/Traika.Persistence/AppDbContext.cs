using Microsoft.EntityFrameworkCore;
using Traika.Domain.Config;
using Traika.Domain.Launch;
using Traika.Persistence.Configurations;
using Traika.Persistence.Configurations.Accounts;
using Traika.Persistence.Configurations.History;
using Traika.Persistence.Configurations.Launch;
using Traika.Persistence.Configurations.Machines;
using Traika.Persistence.Configurations.Settings;
using Traika.Persistence.Configurations.Tokens;
using Traika.Persistence.Configurations.Versions;
using Traika.Persistence.Entities.Accounts;
using Traika.Persistence.Entities.History;
using Traika.Persistence.Entities.Launch;
using Traika.Persistence.Entities.Machines;
using Traika.Persistence.Entities.Settings;
using Traika.Persistence.Entities.Tokens;
using Traika.Persistence.Entities.Versions;

namespace Traika.Persistence;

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

    public DbSet<AgentTokenEntity> AgentTokens => Set<AgentTokenEntity>();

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
            .ApplyConfiguration(new BrowserProfileEntityConfiguration())
            .ApplyConfiguration(new AgentTokenEntityConfiguration());
        SnakeCaseNames.Apply(modelBuilder.Model);
    }
}
