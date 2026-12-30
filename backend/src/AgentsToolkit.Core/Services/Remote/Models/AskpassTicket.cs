namespace AgentsToolkit.Core.Services.Remote.Models;

/// <summary>
///     A password held in memory for one setup run (docs/remote-agents/PLAN.md, decision 10), reachable by
///     <see cref="Reference" /> only: ssh's askpass helper gets the reference in its environment and asks the backend
///     for the password. Disposing the ticket forgets the password; so does its expiry.
/// </summary>
public sealed class AskpassTicket : IDisposable
{
    /// <summary>A random reference (256 bits, hex): it names the password and grants it, so it is never logged.</summary>
    public string Reference { get; }

    private readonly Action<string> _revoke;

    internal AskpassTicket(string reference, Action<string> revoke)
    {
        Reference = reference;
        _revoke = revoke;
    }

    public void Dispose()
    {
        _revoke(Reference);
    }
}
