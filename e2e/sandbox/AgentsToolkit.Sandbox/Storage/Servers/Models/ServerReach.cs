namespace AgentsToolkit.Sandbox.Storage.Servers.Models;

/// <summary>Whether the server answers: up, never reached (timeouts), refusing connections, or cut while connections run.</summary>
public enum ServerReach
{
    Up,
    Unreachable,
    Refused,
    Cut
}
