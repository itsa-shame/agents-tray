using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Launch.Commands;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.StatusLine.Abstractions;
using AgentsToolkit.Core.Services.StatusLine.Editors;
using AgentsToolkit.Core.Services.StatusLine.Records;

namespace AgentsToolkit.Core.Services.Agents.Claude;

/// <summary>
///     Claude Code's status line: run after every reply, it saves the session's context, state and rate limits, with
///     the subscription the launcher put into claude's environment.
/// </summary>
public sealed class ClaudeStatusLine(ClaudePaths paths) : IAgentStatusLine
{
    public string Name => "Claude Code";

    public string Unusable => "has no usable session_id";

    /// <summary>What a session started by 0.13.0 or before carries.</summary>
    private const string OldAccountVariable = "AGENTS_TRAY_ACCOUNT";

    /// <summary>Claude Code honours CLAUDE_CONFIG_DIR: its settings.json is under <see cref="ClaudePaths.ConfigDir" />.</summary>
    public StatusLineFile FileFor(TrayCli cli)
    {
        return StatusLineFile.Claude(paths.SettingsFile, cli.Path);
    }

    public bool Save(string json, AppPaths app)
    {
        var account =
            StatusLineParser.AccountFromEnvironment(Environment.GetEnvironmentVariable(ClaudeCommand.AccountVariable) ??
                                                    Environment.GetEnvironmentVariable(OldAccountVariable));
        if (StatusLineParser.Parse(json, account, DateTimeOffset.UtcNow) is not { } record) return false;

        new StatusStore(app.StatusDir).Write(record);
        return true;
    }
}