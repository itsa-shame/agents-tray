using AgentsTray.Core.Accounts;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Text;

namespace AgentsTray.Core.Config;

/// <summary>
/// The settings and subscriptions in use. Each change is saved first, then published; a demo state
/// (for screenshots) is never saved.
/// </summary>
public sealed class AppState(AppPaths paths, AppConfig config, AccountsState accounts, bool persist = true)
{
    public AppPaths Paths { get; } = paths;

    public AppConfig Config { get; private set; } = config;

    public AccountsState Accounts { get; private set; } = accounts;

    public Texts Texts => Texts.For(Config.Language);

    public event EventHandler? Changed;

    /// <summary>Throws IOException when the file cannot be written; the state stays as it was.</summary>
    public void UpdateConfig(AppConfig config)
    {
        if (persist)
        {
            new AppConfigStore(Paths.ConfigFile).Save(config);
        }

        Config = config;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Throws IOException when the file cannot be written; the state stays as it was.</summary>
    public void UpdateAccounts(AccountsState accounts)
    {
        if (persist)
        {
            new AccountStore(Paths.AccountsFile).Save(accounts);
        }

        Accounts = accounts;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
