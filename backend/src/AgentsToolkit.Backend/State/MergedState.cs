using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Backend.State;

/// <summary>
///     The state as the API publishes it: this computer's settings and subscriptions (AppState saves first, then changes
///     and fires Changed), with every server's subscriptions and own settings after them as the server last published
///     them in this run (<see cref="ServerData" />), also while it is unreachable; a server forgotten here goes with its
///     data. Changed fires after a local change and when a server's published state changes (re-stamped, as this
///     backend's own <c>state.changed</c>), and when a scan of a server brought news for the scans' answers
///     (<see cref="ServerData.IsNews" />): the state is the same then, a client's next scan is not.
/// </summary>
public sealed class MergedState : IBackendState
{
    public AppConfig Config => _state.Config;

    public AccountsState Accounts => Published().Aggregate(_state.Accounts,
        (accounts, data) => accounts.WithServer(data.MachineId, data.Accounts));

    public IReadOnlyList<ServerSettings> Servers => Published().Select(data => data.Settings!).ToList();

    public BackendInfo Info { get; }

    private readonly MachineLinks? _links;
    private readonly AppState _state;

    /// <param name="links">The servers' links; null where there are none (a server's own backend, a screenshot run).</param>
    public MergedState(AppState state, bool savesChanges, MachineLinks? links)
    {
        _state = state;
        _links = links;
        Info = new BackendInfo(state.Paths.DataDir, savesChanges);
        _state.Changed += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
        if (links is not null) links.DataChanged += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? Changed;

    private IEnumerable<ServerData> Published()
    {
        return (_links?.All ?? []).Select(connection => connection.Data).Where(data => data.HasPublished);
    }
}
