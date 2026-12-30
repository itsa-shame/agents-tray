namespace AgentsToolkit.Sandbox.Storage.Servers.Models;

/// <summary>A setup login: its password (none: keys only), how it gets root, an expired password, the keys it accepts.</summary>
public sealed record ScenarioLogin(string User)
{
    public string? Password { get; init; }

    public RootAccessKind Access { get; init; } = RootAccessKind.SudoPassword;

    /// <summary>sudo's flavour: classic sudo or sudo-rs (their refusals read differently).</summary>
    public bool SudoRs { get; init; }

    public bool PasswordExpired { get; init; }

    /// <summary>Public key lines (<c>type base64 [comment]</c>) the login accepts.</summary>
    public IReadOnlyList<string> Keys { get; init; } = [];
}
