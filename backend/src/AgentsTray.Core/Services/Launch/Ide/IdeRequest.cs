namespace AgentsTray.Core.Services.Launch.Ide;

/// <summary>
///     A launch an IDE helper picks up (docs/protocol/ide-helpers.md): a terminal tab titled <paramref name="Title" /> in
///     <paramref name="Folder" />'s window of the app <paramref name="App" />, running <paramref name="Command" />.
/// </summary>
/// <param name="Id">32 hex digits: the file's name, and the <c>run --launch</c> the command carries.</param>
/// <param name="Command">The tray's CLI and its <c>run</c> arguments (with <c>--launch &lt;id&gt;</c>, which its runner reports).</param>
public sealed record IdeRequest(
    string Id,
    string App,
    string Folder,
    string Title,
    IReadOnlyList<string> Command,
    DateTimeOffset Created)
{
    /// <summary>The contract's version; a helper skips a request of a version it does not know.</summary>
    public const int Version = 1;

    /// <summary>The CLI's option that names the launch; its runner reports it to the backend.</summary>
    public const string LaunchOption = "--launch";

    /// <summary>A request's id: 32 lower-case hex digits.</summary>
    public static bool IsId(string? id)
    {
        return id is { Length: 32 } && id.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');
    }
}
