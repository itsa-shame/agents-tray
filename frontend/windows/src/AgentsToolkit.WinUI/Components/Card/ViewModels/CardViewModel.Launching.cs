using AgentsToolkit.WinUI.Components.Card.Helpers;

namespace AgentsToolkit.WinUI.Components.Card.ViewModels;

/// <summary>
///     "New agent" while an agent is on its way: busy from the launch's answer until <c>launch.settled</c>, with a button
///     that cancels it.
/// </summary>
public sealed partial class CardViewModel
{
    private IReadOnlyList<Domain.Folders.FolderState> _folders = [];
    private PendingLaunches _launches = PendingLaunches.None;

    /// <summary>
    ///     The folder mappings as the backend last told them: a server's session row marks its folder's state, a launch's
    ///     tile its first copy, the settings list them.
    /// </summary>
    public IReadOnlyList<Domain.Folders.FolderState> Folders
    {
        get => _folders;
        set
        {
            _folders = value;
            Settings.ShowFolders(value);
            Search.ApplyPlaces(new RecentPlaces(value, Machines));
            if (_launchWait is not null) ShowAccounts(Accounts.Select(item => item.Row).ToList());
        }
    }

    /// <summary>A launch from the card has not opened its agent yet (an IDE can take a while).</summary>
    public bool IsLaunching => _launches.IsBusy;

    /// <summary>"New agent"'s tooltip: what it starts, or that an agent is opening.</summary>
    public string NewAgentButtonTip => IsLaunching ? T.NewAgentOpening : NewAgentTip;

    /// <summary>
    ///     Gives up every launch the card waits on: the card stops waiting now, the backend stops the server's wait for a
    ///     folder's first copy (and that unfinished copy's mapping) or a terminal that has not run its agent yet.
    /// </summary>
    public void CancelLaunches()
    {
        var ids = _launches.Pending.Keys.ToList();
        if (ids.Count == 0) return;

        _launchWait = null;
        ShowLaunches(_launches with { Pending = _launches.Pending.Clear() });
        ShowAccounts(Accounts.Select(item => item.Row).ToList());
        _actions?.CancelLaunches(ids);
    }

    public void LaunchStarted(string id, DateTimeOffset now)
    {
        ShowLaunches(_launches.Started(id, now));
    }

    public void LaunchSettled(string id, DateTimeOffset now)
    {
        ShowLaunches(_launches.Settled(id, now));
        ClearLaunchWait(id);
    }

    /// <summary>Lets go of launches the backend never settled (<see cref="PendingLaunches.MaxAge" />).</summary>
    public void ExpireLaunches(DateTimeOffset now)
    {
        ShowLaunches(_launches.Fresh(now));
    }

    private void ShowLaunches(PendingLaunches launches)
    {
        var was = IsLaunching;
        _launches = launches;
        if (was == IsLaunching) return;

        Raise(nameof(IsLaunching));
        Raise(nameof(NewAgentButtonTip));
    }
}
