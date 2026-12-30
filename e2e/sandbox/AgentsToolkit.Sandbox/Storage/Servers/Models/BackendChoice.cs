namespace AgentsToolkit.Sandbox.Storage.Servers.Models;

/// <summary>Which backend serves the relay: the real server-mode backend where it can run (macOS, Linux), or played answers.</summary>
public enum BackendChoice
{
    Auto,
    Real,
    Played
}
