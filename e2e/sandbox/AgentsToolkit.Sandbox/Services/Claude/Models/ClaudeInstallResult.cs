namespace AgentsToolkit.Sandbox.Services.Claude.Models;

/// <summary>What <c>claude install</c> did: the version it put in place, or why it could not (as Claude Code says it).</summary>
public sealed record ClaudeInstallResult(string? Version, string? Error)
{
    public bool Installed => Error is null;

    public static ClaudeInstallResult Done(string version)
    {
        return new ClaudeInstallResult(version, null);
    }

    public static ClaudeInstallResult Failed(string error)
    {
        return new ClaudeInstallResult(null, error);
    }
}
