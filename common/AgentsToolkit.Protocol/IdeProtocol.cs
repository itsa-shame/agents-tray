namespace AgentsToolkit.Protocol;

/// <summary>
///     The IDE helpers' JSON-RPC on the backend's channel (docs/protocol/ide-helpers.md): a helper attaches and reports its
///     folders and closed tabs; the backend asks it to open, show and close an agent's tab.
/// </summary>
public static class IdeProtocol
{
    /// <summary>This contract's version: a helper attaching with another is refused.</summary>
    public const int Version = 1;

    /// <summary>Helper → backend, request: who it is and what it has open (<see cref="Models.IdeAttach" />).</summary>
    public const string Attach = "ide.attach";

    /// <summary>Helper → backend, notification: its folders again (<see cref="Models.IdeFolders" />).</summary>
    public const string Folders = "ide.folders";

    /// <summary>Helper → backend, notification: a launch's tab closed (<see cref="Models.IdeTabClosed" />).</summary>
    public const string TabClosed = "ide.tabClosed";

    /// <summary>Backend → helper, request: open a launch's tab (<see cref="Models.IdeOpen" />).</summary>
    public const string Open = "ide.open";

    /// <summary>Backend → helper, request: show a launch's tab (<c>{"launch": id}</c>).</summary>
    public const string Focus = "ide.focus";

    /// <summary>Backend → helper, request: close the window that holds a launch's tab (<c>{"launch": id}</c>).</summary>
    public const string Close = "ide.close";

    /// <summary><see cref="Models.IdeOpenResult.Reason" />: the folder is not open in that helper (any more).</summary>
    public const string FolderNotOpen = "folderNotOpen";

    /// <summary><see cref="Models.IdeOpenResult.Reason" />: the command is not the tray's CLI with run, or the id is bad.</summary>
    public const string Refused = "refused";

    /// <summary><see cref="Models.IdeOpenResult.Reason" />: the IDE could not open the terminal.</summary>
    public const string Failed = "failed";

    public static readonly TimeSpan OpenTimeout = TimeSpan.FromSeconds(30);

    public static readonly TimeSpan FocusTimeout = TimeSpan.FromSeconds(3);

    public static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(5);
}
