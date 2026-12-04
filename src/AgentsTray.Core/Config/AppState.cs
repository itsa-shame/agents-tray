using AgentsTray.Core.Paths;
using AgentsTray.Core.Text;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Config;

namespace AgentsTray.Core.Config;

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

    public Texts Texts => Texts.For(Config.Language);

    public event EventHandler? Changed;

    /// <summary>Throws an <see cref="IOException" /> when the change cannot be saved; the state stays as it was.</summary>
    public void UpdateConfig(AppConfig config)
    {
        store.Save(config);
        Config = config;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Throws an <see cref="IOException" /> when the change cannot be saved; the state stays as it was.</summary>
    public void UpdateAccounts(AccountsState accounts)
    {
        store.Save(accounts);
        Accounts = accounts;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
