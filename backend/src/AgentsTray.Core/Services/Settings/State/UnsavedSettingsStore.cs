using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Config;

namespace AgentsTray.Core.Services.Settings.State;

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
