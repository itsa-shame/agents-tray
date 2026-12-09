namespace AgentsTray.Core.Services.Launch.Ide;

/// <summary>
///     The IDE helpers attached to the backend (docs/protocol/ide-helpers.md): a launch waits until a helper of its IDE that
///     has its folder open opens its tab; focus and close go to the helper that runs it.
/// </summary>
public interface IIdeHelpers
{
    /// <summary>Raised when a launch is dropped: no helper opened it within its time, or the helper refused or failed.</summary>
    event Action<IdeRequest>? Dropped;

    /// <summary>The launch waits for a helper of <see cref="IdeRequest.App" /> with <see cref="IdeRequest.Folder" /> open.</summary>
    void Launch(IdeRequest launch);

    /// <summary>Whether an attached helper of <paramref name="app" /> has <paramref name="folder" /> open.</summary>
    bool HasFolder(string app, string folder);

    /// <summary>A launch that did not happen after all (the IDE could not be started): it waits no more.</summary>
    void Cancel(string launchId);

    /// <summary>The helper that runs the launch shows its tab; false when no attached helper runs it.</summary>
    Task<bool> FocusAsync(string launchId, CancellationToken cancel = default);

    /// <summary>The helper that runs the launch closes its window; false when no attached helper runs it, or it declined.</summary>
    Task<bool> CloseAsync(string launchId, CancellationToken cancel = default);
}
