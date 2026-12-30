using System.Globalization;

namespace AgentsToolkit.Sandbox.Services.Ssh.Models;

/// <summary>
///     What one ssh run uses, as OpenSSH settles it: the command line first (<c>-p</c>, <c>-l</c>, <c>-i</c>, <c>-o</c>),
///     then the configuration's values for the host, then the defaults (port 22, the local user, the default identities
///     unless <c>IdentitiesOnly</c>, <c>~/.ssh/known_hosts</c>, host keys asked about).
/// </summary>
public sealed record SshSettings(
    string Alias,
    string HostName,
    int Port,
    string User,
    IReadOnlyList<string> Identities,
    IReadOnlyList<string> KnownHosts,
    string StrictHostKeyChecking,
    bool BatchMode,
    bool Pubkey,
    bool Password,
    bool KbdInteractive,
    int PasswordPrompts)
{
    private static readonly string[] DefaultIdentities = ["id_ed25519", "id_ecdsa", "id_rsa"];

    /// <param name="config">The configuration's keywords for the destination's host (<see cref="SshConfigFile.For" />).</param>
    /// <param name="home">The local home (<c>~</c>).</param>
    public static SshSettings Of(SshArguments args, IReadOnlyDictionary<string, IReadOnlyList<string>> config, string home)
    {
        var at = args.Destination.LastIndexOf('@');
        var alias = at >= 0 ? args.Destination[(at + 1)..] : args.Destination;
        string? Value(string keyword) => args.Option(keyword) ?? (config.TryGetValue(keyword, out var values) && values.Count > 0 ? values[0] : null);
        IReadOnlyList<string>? Values(string keyword) => args.Option(keyword) is { } given
            ? SshConfigFile.Values(given)
            : config.TryGetValue(keyword, out var values) ? values : null;

        var identitiesOnly = Yes(Value("IdentitiesOnly"), false);
        var identities = args.Identities.Concat(Values("IdentityFile") ?? []).Select(file => SshConfigFile.Expand(file, home)).ToList();
        if (!identitiesOnly) identities.AddRange(DefaultIdentities.Select(name => Path.Combine(home, ".ssh", name)));

        return new SshSettings(alias,
            Value("HostName") ?? alias,
            args.Port ?? (Value("Port") is { } port ? int.Parse(port, CultureInfo.InvariantCulture) : 22),
            args.User ?? (at >= 0 ? args.Destination[..at] : null) ?? Value("User") ?? LocalUser(),
            identities,
            (Values("UserKnownHostsFile") ?? ["~/.ssh/known_hosts", "~/.ssh/known_hosts2"])
            .Where(file => file != "none").Select(file => SshConfigFile.Expand(file, home)).ToList(),
            (Value("StrictHostKeyChecking") ?? "ask").ToLowerInvariant(),
            Yes(Value("BatchMode"), false),
            Yes(Value("PubkeyAuthentication"), true),
            Yes(Value("PasswordAuthentication"), true),
            Yes(Value("KbdInteractiveAuthentication") ?? Value("ChallengeResponseAuthentication"), true),
            Value("NumberOfPasswordPrompts") is { } prompts ? int.Parse(prompts, CultureInfo.InvariantCulture) : 3);
    }

    private static bool Yes(string? value, bool fallback)
    {
        return value is null ? fallback : value.Equals("yes", StringComparison.OrdinalIgnoreCase) || value == "true";
    }

    private static string LocalUser()
    {
        return Environment.GetEnvironmentVariable("USER") ?? Environment.GetEnvironmentVariable("USERNAME") ?? "user";
    }
}
