using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Config;

namespace AgentsTray.Core.Config;

/// <summary>
///     Where <see cref="AppState" /> saves the settings and subscriptions in use: the settings database
///     (AgentsTray.Persistence), or <see cref="UnsavedSettingsStore" /> for a state that is never saved.
/// </summary>
public interface ISettingsStore
{
    /// <exception cref="IOException">The settings could not be saved; nothing of them was.</exception>
    void Save(AppConfig config);

    /// <exception cref="IOException">The subscriptions could not be saved; nothing of them was.</exception>
    void Save(AccountsState accounts);
}

/// <summary>
///     Saves nothing: the demo state (screenshots), and a run whose settings database could not be read, which keeps its
///     changes in memory rather than overwrite settings it never read.
/// </summary>
public sealed class UnsavedSettingsStore : ISettingsStore
{
    public void Save(AppConfig config)
    {
    }

    public void Save(AccountsState accounts)
    {
    }
}
