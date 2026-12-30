using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Core.Services.Settings.State;

/// <summary>
///     Where <see cref="AppState" /> saves the settings and subscriptions in use: the settings database
///     (AgentsToolkit.Persistence), or <see cref="UnsavedSettingsStore" /> for a state that is never saved.
/// </summary>
public interface ISettingsStore
{
    /// <exception cref="IOException">The settings could not be saved; nothing of them was.</exception>
    void Save(AppConfig config);

    /// <exception cref="IOException">The subscriptions could not be saved; nothing of them was.</exception>
    void Save(AccountsState accounts);
}
