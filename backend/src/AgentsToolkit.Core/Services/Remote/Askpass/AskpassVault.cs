using System.Security.Cryptography;
using AgentsToolkit.Core.Services.Remote.Models;

namespace AgentsToolkit.Core.Services.Remote.Askpass;

/// <summary>
///     The passwords of setup runs, in memory only (docs/remote-agents/PLAN.md, decision 10): never on disk, never in a
///     log. Each is reached by its ticket's random reference until the ticket is disposed (the run ended) or its lifetime
///     ran out; its characters are cleared then.
/// </summary>
public sealed class AskpassVault(TimeProvider clock)
{
    /// <summary>How long a password is kept at most, should its run never end.</summary>
    public static readonly TimeSpan DefaultLifetime = TimeSpan.FromMinutes(30);

    private const int ReferenceBytes = 32;

    private readonly Lock _gate = new();
    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);

    public AskpassVault() : this(TimeProvider.System)
    {
    }

    /// <summary>Keeps the password for one setup run.</summary>
    public AskpassTicket Issue(string password, TimeSpan? lifetime = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        var reference = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(ReferenceBytes));
        lock (_gate)
        {
            DropExpired();
            _entries[reference] = new Entry(password.ToCharArray(), clock.GetUtcNow() + (lifetime ?? DefaultLifetime));
        }

        return new AskpassTicket(reference, Revoke);
    }

    /// <summary>The password of a live ticket; null for a reference it does not hold (made up, revoked, expired).</summary>
    public string? Answer(string reference)
    {
        lock (_gate)
        {
            DropExpired();
            return _entries.TryGetValue(reference, out var entry) ? new string(entry.Password) : null;
        }
    }

    private void Revoke(string reference)
    {
        lock (_gate)
        {
            if (_entries.Remove(reference, out var entry)) entry.Clear();
        }
    }

    private void DropExpired()
    {
        var now = clock.GetUtcNow();
        foreach (var (reference, entry) in _entries.Where(pair => pair.Value.Until <= now).ToList())
        {
            entry.Clear();
            _entries.Remove(reference);
        }
    }

    private sealed record Entry(char[] Password, DateTimeOffset Until)
    {
        public void Clear()
        {
            Array.Clear(Password);
        }
    }
}
