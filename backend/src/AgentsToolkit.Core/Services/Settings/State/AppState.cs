using AgentsToolkit.Core.Paths;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Core.Services.Settings.State;

/// <summary>
///     The settings and subscriptions in use. Each change is saved first, then published. The store is the settings
///     database, or <see cref="UnsavedSettingsStore" /> for a state that is never saved: the demo (screenshots), or a
///     run whose settings could not be read.
/// </summary>
public sealed class AppState(AppPaths paths, AppConfig config, AccountsState accounts, ISettingsStore store)
{
    public AppPaths Paths { get; } = paths;

    public AppConfig Config { get; private set; } = config;

    public AccountsState Accounts { get; private set; } = accounts;

    public event EventHandler? Changed;

    private readonly Lock _gate = new();

    /// <summary>Throws an <see cref="IOException" /> when the change cannot be saved; the state stays as it was.</summary>
    public void UpdateConfig(AppConfig config)
    {
        lock (_gate)
        {
            store.Save(config);
            Config = config;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     A change made on the settings as they are at that moment (no other change slips between the read and the save),
    ///     saved, and published unless <paramref name="publish" /> is false: the folder mappings' own bookkeeping (the refs
    ///     of an exchange, docs/remote-agents/PLAN.md R1's note), which no client sees, publishes nothing.
    /// </summary>
    /// <exception cref="IOException">The change cannot be saved; the state stays as it was.</exception>
    public AppConfig ChangeConfig(Func<AppConfig, AppConfig> change, bool publish)
    {
        AppConfig next;
        lock (_gate)
        {
            next = change(Config);
            if (next == Config) return next;

            store.Save(next);
            Config = next;
        }

        if (publish) Changed?.Invoke(this, EventArgs.Empty);
        return next;
    }

    /// <summary>Throws an <see cref="IOException" /> when the change cannot be saved; the state stays as it was.</summary>
    public void UpdateAccounts(AccountsState accounts)
    {
        store.Save(accounts);
        Accounts = accounts;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
