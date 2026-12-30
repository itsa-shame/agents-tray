using System.Globalization;
using System.Windows.Input;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Common.Text;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Folders.ViewModels;

/// <summary>
///     Settings › Machines › Mutagen (docs/remote-agents/ui.md): what the tray's own Mutagen is on this computer, as
///     <c>folders.mutagen</c> tells it. Its version and whether it is downloaded, its program and data folder, whether
///     its daemon runs, and the daemon's sessions in Mutagen's own words, each with the mapping it keeps in step. Facts
///     only: nothing here starts, stops or changes anything. Read when the page shows and on Refresh.
/// </summary>
public sealed class MutagenViewModel : ObservableObject
{
    private const string Watching = "watching";

    public Texts T
    {
        get => _texts;
        private set => Set(ref _texts, value);
    }

    /// <summary>The facts were read at least once: the page shows them (before that, nothing but the help).</summary>
    public bool HasInfo => _info is not null;

    public string VersionText => _info is not { } info ? ""
        : info.Installed ? info.Version
        : Texts.Fill(T.MutagenNotDownloaded, info.Version);

    public string ProgramText => _info?.Executable ?? "";

    public string DataFolderText => _info?.DataFolder ?? "";

    public string DaemonText => _info?.DaemonRunning == true ? T.MutagenDaemonRunning : T.MutagenDaemonStopped;

    /// <summary>Why the facts or the sessions could not be read; null when they were.</summary>
    public string? Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value)) Raise(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    public IReadOnlyList<MutagenSessionRow> Rows
    {
        get => _rows;
        private set
        {
            if (!SetList(ref _rows, value)) return;

            Raise(nameof(HasSessions));
            Raise(nameof(HasNoSessions));
        }
    }

    public bool HasSessions => Rows.Count > 0;

    public bool HasNoSessions => HasInfo && Rows.Count == 0;

    public ICommand RefreshCommand { get; }

    private readonly IFoldersActions _actions;
    private string? _error;
    private MutagenInfo? _info;
    private IReadOnlyList<Machine> _machines = [];
    private int _reads;
    private IReadOnlyList<MutagenSessionRow> _rows = [];
    private Texts _texts;

    public MutagenViewModel(IFoldersActions actions, Texts texts)
    {
        _actions = actions;
        _texts = texts;
        RefreshCommand = new RelayCommand(Refresh);
    }

    /// <summary>The machines as the backend lists them: a session's server shows by its name.</summary>
    public void ShowMachines(IReadOnlyList<Machine> machines)
    {
        _machines = machines;
        ShowInfo();
    }

    public void ShowTexts(Texts texts)
    {
        T = texts;
        ShowInfo();
    }

    /// <summary>The page shows, or Refresh was pressed: the facts are read again.</summary>
    public void Refresh()
    {
        _ = ReadAsync();
    }

    /// <summary>The facts as <c>folders.mutagen</c> gave them.</summary>
    public void Show(MutagenInfo info)
    {
        _info = info;
        Error = info.Error is { Length: > 0 } error ? Texts.Fill(T.MutagenError, error.Trim()) : null;
        ShowInfo();
    }

    /// <summary>Reads the facts; of two reads under way the later one's answer shows.</summary>
    public async Task ReadAsync()
    {
        var read = ++_reads;
        try
        {
            var info = await _actions.MutagenAsync();
            if (read == _reads) Show(info);
        }
        catch (BackendException error)
        {
            if (read == _reads) Error = $"{T.ActionError}: {error.Message}";
        }
    }

    private void ShowInfo()
    {
        Rows = _info?.Sessions.Select(RowOf).ToList() ?? [];
        Raise(nameof(HasInfo));
        Raise(nameof(HasNoSessions));
        Raise(nameof(VersionText));
        Raise(nameof(ProgramText));
        Raise(nameof(DataFolderText));
        Raise(nameof(DaemonText));
    }

    private MutagenSessionRow RowOf(MutagenSessionInfo session)
    {
        var (status, level) = StatusOf(session);
        var server = _machines.FirstOrDefault(machine => machine.Id == session.MachineId)?.Name ??
                     session.MachineId ?? "";
        return new MutagenSessionRow(session.Name,
            session.LocalFolder ?? T.MutagenNoMapping, server, status, level,
            session.SuccessfulCycles.ToString(CultureInfo.InvariantCulture), DetailOf(session));
    }

    /// <summary>Mutagen's word for the status, with what holds the session back; how much it wants the user.</summary>
    private (string Text, StateLevel Level) StatusOf(MutagenSessionInfo session)
    {
        if (session.Paused) return (Texts.Fill(T.MutagenSessionPaused, session.Status), StateLevel.Caution);
        if (!session.ServerConnected) return (Texts.Fill(T.MutagenServerOff, session.Status), StateLevel.Caution);
        if (session.Conflicts > 0)
            return ($"{session.Status}, {T.ConflictCount(session.Conflicts)}", StateLevel.Critical);
        if (session.LastError is { Length: > 0 }) return (session.Status, StateLevel.Critical);

        return (session.Status, session.Status == Watching ? StateLevel.Normal : StateLevel.Busy);
    }

    /// <summary>"at-… · sync_… · here: 1204 files, 18.4 MB · server: 1204 files, 18.4 MB · the last error".</summary>
    private string DetailOf(MutagenSessionInfo session)
    {
        var parts = new List<string>
        {
            session.Name,
            session.Identifier,
            Texts.Fill(T.MutagenSideHere, session.LocalFiles, Formatting.Size(session.LocalBytes, T.Language)),
            Texts.Fill(T.MutagenSideServer, session.ServerFiles, Formatting.Size(session.ServerBytes, T.Language))
        };
        if (session.LastError is { Length: > 0 } error) parts.Add(error.Trim());
        return string.Join(" · ", parts);
    }
}
