using System.Buffers.Text;
using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;

namespace AgentsToolkit.Domain.Config.Tokens;

/// <summary>
///     The texts of the <see cref="AgentTokens" />, by token id. They stay in the backend and in its encrypted database:
///     never on the wire with the settings and never in a log (<see cref="ToString" /> names none). Immutable, compared by
///     value.
/// </summary>
public sealed class AgentTokenSecrets : IEquatable<AgentTokenSecrets>
{
    /// <summary>What every token starts with, so one found in a file or a paste is known for what it is.</summary>
    public const string Prefix = "atk_";

    public static readonly AgentTokenSecrets None = new(ImmutableDictionary.Create<string, string>(StringComparer.Ordinal));

    private const int RandomBytes = 32;

    private readonly ImmutableDictionary<string, string> _byId;

    private AgentTokenSecrets(ImmutableDictionary<string, string> byId)
    {
        _byId = byId;
    }

    public bool Equals(AgentTokenSecrets? other)
    {
        return other is not null && _byId.Count == other._byId.Count &&
               _byId.All(entry => other._byId.TryGetValue(entry.Key, out var secret) && secret == entry.Value);
    }

    /// <summary>The token's text; null when there is no such token.</summary>
    public string? Of(string id)
    {
        return _byId.GetValueOrDefault(id);
    }

    public AgentTokenSecrets With(string id, string secret)
    {
        return new AgentTokenSecrets(_byId.SetItem(id, secret));
    }

    /// <summary>One for each of the tokens: kept where there is one, made for a new token, gone with a deleted one.</summary>
    public AgentTokenSecrets For(AgentTokens tokens)
    {
        var next = tokens.Items.Aggregate(None, (secrets, token) => secrets.With(token.Id, Of(token.Id) ?? New()));
        return Equals(next) ? this : next;
    }

    /// <summary>The id of the token whose text this is; null for any other text. Every token is compared, in constant time.</summary>
    public string? Match(string? secret)
    {
        if (string.IsNullOrEmpty(secret)) return null;

        var given = Encoding.UTF8.GetBytes(secret);
        string? found = null;
        foreach (var (id, text) in _byId)
            if (CryptographicOperations.FixedTimeEquals(given, Encoding.UTF8.GetBytes(text)))
                found = id;
        return found;
    }

    private static string New()
    {
        return Prefix + Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(RandomBytes));
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as AgentTokenSecrets);
    }

    public override int GetHashCode()
    {
        return _byId.Count;
    }

    public override string ToString()
    {
        return $"{_byId.Count} tokens";
    }

    public static bool operator ==(AgentTokenSecrets? left, AgentTokenSecrets? right)
    {
        return left?.Equals(right) ?? right is null;
    }

    public static bool operator !=(AgentTokenSecrets? left, AgentTokenSecrets? right)
    {
        return !(left == right);
    }
}
