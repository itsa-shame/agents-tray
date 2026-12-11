using AgentsTray.WinUI.Components.Card.Helpers;

namespace AgentsTray.WinUI.Components.Card.ViewModels;

/// <summary>"New agent" while an agent is on its way: busy from the launch's answer until <c>launch.settled</c>.</summary>
public sealed partial class CardViewModel
{
    private PendingLaunches _launches = PendingLaunches.None;

    /// <summary>The folder mappings as the backend last told them (a server's session row marks its folder's state).</summary>
    public IReadOnlyList<Domain.Folders.FolderState> Folders { get; set; } = [];

    /// <summary>A launch from the card has not opened its agent yet (an IDE can take a while).</summary>
    public bool IsLaunching => _launches.IsBusy;

    /// <summary>"New agent"'s tooltip: what it starts, or that an agent is opening.</summary>
    public string NewAgentButtonTip => IsLaunching ? T.NewAgentOpening : NewAgentTip;

    public void LaunchStarted(string id, DateTimeOffset now)
    {
        ShowLaunches(_launches.Started(id, now));
    }

    public void LaunchSettled(string id, DateTimeOffset now)
    {
        ShowLaunches(_launches.Settled(id, now));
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
