using Traika.Core.Services.Settings.State;
using Traika.Domain.Accounts;
using Traika.Domain.Config;
using Traika.Persistence.Mapping;
using Traika.Persistence.Repositories;

namespace Traika.Persistence;

/// <summary>
///     The settings database as <see cref="AppState" />'s store: each save is one unit of work that writes the
///     differences from the stored rows and commits them together.
/// </summary>
public sealed class DatabaseSettingsStore(IUnitOfWorkFactory units) : ISettingsStore
{
    /// <exception cref="StorageException">The database could not be written; nothing was.</exception>
    public void Save(AppConfig config)
    {
        using var work = units.Begin();
        AppConfigMapper.Write(work, config);
        work.Commit();
    }

    /// <exception cref="StorageException">The database could not be written; nothing was.</exception>
    public void Save(AccountsState accounts)
    {
        using var work = units.Begin();
        AccountsMapper.Write(work, accounts);
        work.Commit();
    }
}
