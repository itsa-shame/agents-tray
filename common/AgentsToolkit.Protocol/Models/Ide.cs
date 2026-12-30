namespace AgentsToolkit.Protocol.Models;

/// <summary>
///     What an IDE helper says first (<see cref="IdeProtocol.Attach" />): the contract it speaks, the IDE (its launch
///     method's code), its process, its own and the IDE's version, the folders open in it and the launches whose tabs it
///     still runs (after the backend restarted).
/// </summary>
public sealed record IdeAttach(
    int Protocol,
    string App,
    int Pid,
    string Plugin,
    string Ide,
    IReadOnlyList<string> Folders,
    IReadOnlyList<string> Launches);

/// <summary>The backend's answer to <see cref="IdeAttach" />: its contract, process and build.</summary>
public sealed record IdeWelcome(int Protocol, int Pid, string? Build);

/// <summary>A helper's folders again (<see cref="IdeProtocol.Folders" />).</summary>
public sealed record IdeFolders(IReadOnlyList<string> Folders);

/// <summary>The tab of a launch closed (<see cref="IdeProtocol.TabClosed" />).</summary>
public sealed record IdeTabClosed(string Launch);

/// <summary>Open a launch's terminal tab in <see cref="Folder" />, titled <see cref="Title" />, running <see cref="Command" />.</summary>
public sealed record IdeOpen(string Launch, string Folder, string Title, IReadOnlyList<string> Command);

/// <summary>
///     The answer to <see cref="IdeOpen" />: opened, or why not (<see cref="IdeProtocol.FolderNotOpen" />,
///     <see cref="IdeProtocol.Refused" />, <see cref="IdeProtocol.Failed" />) with the helper's own words.
/// </summary>
public sealed record IdeOpenResult(bool Opened, string? Reason = null, string? Message = null);

/// <summary>The answer to <see cref="IdeProtocol.Focus" />: false for a launch the helper does not run.</summary>
public sealed record IdeFocusResult(bool Shown);

/// <summary>The answer to <see cref="IdeProtocol.Close" />, sent before the window closes: false for a launch it does not run.</summary>
public sealed record IdeCloseResult(bool Closing);
