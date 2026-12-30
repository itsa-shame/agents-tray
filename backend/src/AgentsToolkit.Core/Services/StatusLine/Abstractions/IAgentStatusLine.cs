using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.StatusLine.Editors;

namespace AgentsToolkit.Core.Services.StatusLine.Abstractions;

/// <summary>
///     What an agent with a status line (Claude Code, the Antigravity CLI) brings to it: the settings file the command
///     goes into, and how one of its inputs (the session's state as JSON) is saved for the tray.
/// </summary>
public interface IAgentStatusLine
{
    /// <summary>The agent as the status line's messages name it: "Claude Code", "Antigravity".</summary>
    string Name { get; }

    /// <summary>What an input lacks when it cannot be saved, in the message after "is not JSON or".</summary>
    string Unusable { get; }

    /// <summary>The agent's own settings file on this machine, with the command that runs <paramref name="cli" />.</summary>
    StatusLineFile FileFor(TrayCli cli);

    /// <summary>
    ///     Saves one input for the tray; false when it is not usable. Throws <see cref="IOException" />,
    ///     <see cref="UnauthorizedAccessException" />, <see cref="ArgumentException" /> or
    ///     <see cref="InvalidOperationException" />.
    /// </summary>
    bool Save(string json, AppPaths app);
}