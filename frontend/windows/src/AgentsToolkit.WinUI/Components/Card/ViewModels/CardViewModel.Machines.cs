using System.Collections.Immutable;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.WinUI.Components.Card.Helpers;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Components.Folders.Helpers;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Card.ViewModels;

/// <summary>
///     The card's servers (docs/remote-agents/ui.md, The card): a server's tile names its machine and, while the machine
///     cannot be reached, is drawn faint with "New agent" waiting and saying why; a server's session row names its
///     machine, attaches a terminal to a detached session (busy until a terminal shows it), opens the local folder its
///     copy is of, and opens a folder's conflicts in the settings; a launch on a server shows its folder's first copy on
///     the tile and the launch line until the call returns.
/// </summary>
public sealed partial class CardViewModel
{
    /// <summary>How long a session waits for its attached terminal before the row stops looking busy.</summary>
    private static readonly TimeSpan AttachWait = TimeSpan.FromSeconds(45);

    private ImmutableDictionary<string, DateTimeOffset> _attaching = ImmutableDictionary<string, DateTimeOffset>.Empty;
    private bool _canStartAgent = true;
    private string _launchNote = "";
    private (string Placeholder, LaunchRequest Request)? _launchWait;
    private bool _isLaunchCopying;
    private bool _isLaunchCopyUnmeasured;
    private double _launchCopyPercent;
    private IReadOnlyList<Machine> _machines = [];

    /// <summary>The machines as the backend last told them (the tiles' and rows' marks; set by the shell).</summary>
    public IReadOnlyList<Machine> Machines
    {
        get => _machines;
        set
        {
            _machines = value;
            Search.ApplyPlaces(new RecentPlaces(Folders, value));
        }
    }

    /// <summary>"New agent" can start the selected tile's agent: its machine can be reached.</summary>
    public bool CanStartAgent
    {
        get => _canStartAgent;
        private set => Set(ref _canStartAgent, value);
    }

    /// <summary>
    ///     Under the launch line while a launch on a server waits for its folder's first copy: "Copying to build box:
    ///     files: 120 of 300"; else why the selected server cannot be reached; empty otherwise.
    /// </summary>
    public string LaunchNote
    {
        get => _launchNote;
        private set
        {
            if (Set(ref _launchNote, value)) Raise(nameof(HasLaunchNote));
        }
    }

    public bool HasLaunchNote => LaunchNote.Length > 0;

    /// <summary>A launch on a server waits for its folder: the bar under the note shows the first copy.</summary>
    public bool IsLaunchCopying
    {
        get => _isLaunchCopying;
        private set => Set(ref _isLaunchCopying, value);
    }

    /// <summary>How far the first copy is, 0 to 100 (by bytes when their total is known, else by files).</summary>
    public double LaunchCopyPercent
    {
        get => _launchCopyPercent;
        private set => Set(ref _launchCopyPercent, value);
    }

    /// <summary>No total known yet (the copy is being prepared or counted): the bar runs without a value.</summary>
    public bool IsLaunchCopyUnmeasured
    {
        get => _isLaunchCopyUnmeasured;
        private set => Set(ref _isLaunchCopyUnmeasured, value);
    }

    /// <summary>A conflicts mark was clicked: the settings open on that folder.</summary>
    public event EventHandler<FolderState>? FolderRequested;

    /// <summary>A server's mark was clicked: Settings › Machines opens on it.</summary>
    public event EventHandler<string>? MachineRequested;

    /// <summary>A launch on a server is on its way (the shell tells it): its folder's first copy shows on the tile.</summary>
    public void LaunchWaiting(string placeholder, LaunchRequest request)
    {
        _launchWait = (placeholder, request);
        ShowAccounts(Accounts.Select(item => item.Row).ToList());
    }

    /// <summary>Settings › Machines on a tile's machine (its mark's click).</summary>
    public void ShowMachine(string machineId)
    {
        MachineRequested?.Invoke(this, machineId);
    }

    private string MachineNameOf(string? machineId)
    {
        return MachineIds.IsLocal(machineId)
            ? ""
            : Machines.FirstOrDefault(machine => machine.Id == machineId)?.Name ?? machineId!;
    }

    private static string AttachKey(string? machineId, int pid)
    {
        return $"{machineId}:{pid}";
    }

    /// <summary>
    ///     A click on a detached row attaches a terminal: the row looks busy until one shows the session. A headless run has
    ///     no window to go to.
    /// </summary>
    private async Task FocusAsync(ICardActions actions, SessionRow row)
    {
        if (row.Headless) return;

        if (row is { IsServer: true, Detached: true })
        {
            if (row.Attaching) return;

            _attaching = _attaching.SetItem(AttachKey(row.MachineId, row.Pid), DateTimeOffset.UtcNow);
            Sessions = Sessions.Select(item => item.Row.Pid == row.Pid && item.Row.MachineId == row.MachineId
                ? item with { Row = item.Row with { Attaching = true } }
                : item).ToList();
        }

        await actions.FocusAsync(row);
    }

    /// <summary>The attaches still waited on: of sessions still detached, not older than <see cref="AttachWait" />.</summary>
    private ImmutableDictionary<string, DateTimeOffset> FreshAttaches(SessionsSnapshot snapshot)
    {
        var detached = snapshot.Sessions.Where(session => session.IsDetached)
            .Select(session => AttachKey(session.MachineId, session.Pid)).ToHashSet();
        var now = DateTimeOffset.UtcNow;
        return _attaching.RemoveRange(_attaching
            .Where(entry => !detached.Contains(entry.Key) || now - entry.Value > AttachWait)
            .Select(entry => entry.Key));
    }

    private void RequestFolder(SessionRow row)
    {
        if (row.MachineId is not { } machine || row.LocalFolder is not { } local) return;

        if (Folders.FirstOrDefault(folder => folder.IsOf(machine, local)) is { } mapping)
            FolderRequested?.Invoke(this, mapping);
    }

    /// <summary>The launch waited on, while its call has not returned and its folder's first copy goes on.</summary>
    private FolderState? WaitedFolder()
    {
        if (_launchWait is not { Request: var request } || request.MachineId is not { } machine) return null;

        return Folders.FirstOrDefault(folder => folder.MachineId == machine &&
                                                SameFolder(folder.LocalFolder, request.Folder));
    }

    /// <summary>The first copy's progress on the tile that launched it: 0 to 100, or null for none.</summary>
    private double? LaunchProgressOf(AccountRow row)
    {
        if (_launchWait is not { Request: var request } ||
            SubscriptionKeys.Of(request.MachineId, request.AccountId) != row.Key ||
            WaitedFolder() is not { } folder || !FolderStates.IsBeforeFirstPassEnd(folder)) return null;

        return FolderStates.Percent(folder.Progress) ?? 0;
    }

    /// <summary>
    ///     The launch line's note: a first copy's progress with its bar, else why the selected server cannot be reached.
    /// </summary>
    private void ShowLaunchNote(AccountRow? selected)
    {
        var waited = WaitedFolder();
        if (waited is not null && FolderStates.IsBeforeFirstPassEnd(waited))
        {
            var name = MachineNameOf(waited.MachineId);
            var copying = waited.Activity == FolderActivity.FirstPass;
            LaunchNote = copying
                ? Texts.Fill(T.LaunchCopying, name, FolderStates.Progress(waited.Progress, T) ?? T.FolderCopying)
                : Texts.Fill(T.LaunchPreparing, name);
            var percent = copying ? FolderStates.Percent(waited.Progress) : null;
            LaunchCopyPercent = percent ?? 0;
            IsLaunchCopyUnmeasured = percent is null;
            IsLaunchCopying = true;
            return;
        }

        IsLaunchCopying = false;
        LaunchNote = selected is { IsAvailable: false } ? selected.UnavailableText : "";
    }

    private void ClearLaunchWait(string id)
    {
        if (_launchWait?.Placeholder != id) return;

        _launchWait = null;
        ShowAccounts(Accounts.Select(item => item.Row).ToList());
    }

    private static bool SameFolder(string first, string second)
    {
        return string.Equals(first.TrimEnd('\\', '/'), second.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
    }
}
